using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml;

namespace CloneSpotify.Services;

public sealed class YouTubeCandidateDto
{
    public string VideoId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public int Duration { get; set; }
    public int Score { get; set; }
}

public sealed class YouTubeResolveResult
{
    public bool Success { get; set; }
    public string Reason { get; set; } = "none";
    public string ErrorMessage { get; set; } = string.Empty;
    public List<YouTubeCandidateDto> Candidates { get; set; } = new();
}

public sealed class YouTubeTrackResolverService
{
    private const int MaxDurationDiffSeconds = 45;
    private static readonly TimeSpan SuccessCacheTtl = TimeSpan.FromDays(7);
    private static readonly TimeSpan FailureCacheTtl = TimeSpan.FromMinutes(2);

    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<YouTubeTrackResolverService> _logger;
    private readonly string _cacheFilePath;

    private static readonly SemaphoreSlim CacheIoLock = new(1, 1);
    private static bool _cacheLoaded;
    private static readonly ConcurrentDictionary<string, CacheEntry> MemoryCache = new();

    public YouTubeTrackResolverService(
        HttpClient http,
        IConfiguration config,
        IWebHostEnvironment env,
        ILogger<YouTubeTrackResolverService> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
        _cacheFilePath = Path.Combine(env.ContentRootPath, "Data", "track_resolve_cache.json");
    }

    public bool IsApiKeyConfigured => !string.IsNullOrWhiteSpace(GetApiKey());

    private string GetApiKey()
    {
        var key = _config["YouTube:ApiKey"];
        if (!string.IsNullOrWhiteSpace(key) && !key.Contains("ВСТАВЬ_СЮДА", StringComparison.OrdinalIgnoreCase))
        {
            return key.Trim();
        }

        var envKey = Environment.GetEnvironmentVariable("YOUTUBE_API_KEY");
        return string.IsNullOrWhiteSpace(envKey) ? string.Empty : envKey.Trim();
    }

    public async Task<YouTubeResolveResult> ResolveExactAsync(
        string title,
        string artist,
        int expectedDurationSeconds,
        CancellationToken ct = default)
    {
        var cleanTitle = (title ?? string.Empty).Trim();
        var cleanArtist = (artist ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleanTitle))
        {
            return new YouTubeResolveResult
            {
                Success = false,
                Reason = "invalid_input",
                ErrorMessage = "Track title is empty."
            };
        }

        await EnsureCacheLoadedAsync(ct);

        var cacheKey = BuildCacheKey(cleanArtist, cleanTitle, expectedDurationSeconds);
        if (MemoryCache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTimeOffset.UtcNow)
        {
            if (cached.Candidates.Count > 0)
            {
                return new YouTubeResolveResult
                {
                    Success = true,
                    Reason = "cache",
                    Candidates = cached.Candidates
                };
            }

            return new YouTubeResolveResult
            {
                Success = false,
                Reason = "no_exact_match",
                ErrorMessage = "No exact embeddable YouTube match found for this track."
            };
        }

        var apiKey = GetApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new YouTubeResolveResult
            {
                Success = false,
                Reason = "missing_api_key",
                ErrorMessage = "YouTube API key is not configured in appsettings.json."
            };
        }

        var coreTitle = TrackMatchHelper.StripTitleDecorators(cleanTitle);
        if (string.IsNullOrWhiteSpace(coreTitle))
        {
            coreTitle = cleanTitle;
        }

        var queries = new List<string>();
        if (!string.IsNullOrWhiteSpace(cleanArtist)
            && !cleanArtist.Equals("Artist", StringComparison.OrdinalIgnoreCase)
            && !cleanArtist.Equals("Unknown Artist", StringComparison.OrdinalIgnoreCase))
        {
            queries.Add($"{cleanArtist} - {coreTitle}");
            queries.Add($"{cleanArtist} {coreTitle} official audio");
        }
        else
        {
            queries.Add($"{coreTitle} official audio");
        }

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var verifiedCandidates = new List<YouTubeCandidateDto>();

        foreach (var query in queries)
        {
            var searchResult = await SearchCandidateIdsAsync(query, apiKey, ct);
            if (searchResult.IsQuotaExceeded)
            {
                return new YouTubeResolveResult
                {
                    Success = false,
                    Reason = "quota_exceeded",
                    ErrorMessage = "YouTube Data API daily quota exceeded."
                };
            }

            if (!searchResult.Succeeded)
            {
                return new YouTubeResolveResult
                {
                    Success = false,
                    Reason = "api_error",
                    ErrorMessage = searchResult.ErrorMessage
                };
            }

            var newIds = searchResult.VideoIds.Where(id => seenIds.Add(id)).ToList();
            if (newIds.Count == 0)
            {
                continue;
            }

            var details = await FetchVideoDetailsAsync(newIds, apiKey, ct);
            foreach (var video in details)
            {
                var evaluated = EvaluateCandidate(video, cleanTitle, cleanArtist, expectedDurationSeconds);
                if (evaluated != null)
                {
                    verifiedCandidates.Add(evaluated);
                }
            }

            // Если первый поиск уже дал точные совпадения — не тратим лишние 100 единиц квоты
            if (verifiedCandidates.Count > 0)
            {
                break;
            }
        }

        var ranked = verifiedCandidates
            .GroupBy(c => c.VideoId, StringComparer.Ordinal)
            .Select(g => g.OrderByDescending(x => x.Score).First())
            .OrderByDescending(c => c.Score)
            .Take(5)
            .ToList();

        if (ranked.Count > 0)
        {
            MemoryCache[cacheKey] = new CacheEntry
            {
                Candidates = ranked,
                ExpiresAt = DateTimeOffset.UtcNow.Add(SuccessCacheTtl)
            };
            await PersistCacheAsync(ct);

            return new YouTubeResolveResult
            {
                Success = true,
                Reason = "ok",
                Candidates = ranked
            };
        }

        MemoryCache[cacheKey] = new CacheEntry
        {
            Candidates = new List<YouTubeCandidateDto>(),
            ExpiresAt = DateTimeOffset.UtcNow.Add(FailureCacheTtl)
        };

        return new YouTubeResolveResult
        {
            Success = false,
            Reason = "no_exact_match",
            ErrorMessage = $"No exact embeddable YouTube version found for \"{cleanTitle}\"."
        };
    }

    private async Task<(bool Succeeded, bool IsQuotaExceeded, string ErrorMessage, List<string> VideoIds)> SearchCandidateIdsAsync(
        string query,
        string apiKey,
        CancellationToken ct)
    {
        var url = "https://www.googleapis.com/youtube/v3/search"
            + "?part=snippet"
            + "&type=video"
            + "&videoEmbeddable=true"
            + "&videoSyndicated=true"
            + "&maxResults=12"
            + $"&q={Uri.EscapeDataString(query)}"
            + $"&key={Uri.EscapeDataString(apiKey)}";

        try
        {
            using var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                var quotaHit = body.Contains("quotaExceeded", StringComparison.OrdinalIgnoreCase)
                    || body.Contains("dailyLimitExceeded", StringComparison.OrdinalIgnoreCase);

                _logger.LogWarning("YouTube search.list failed with {StatusCode}: {Body}", response.StatusCode, body);
                return (false, quotaHit, quotaHit
                    ? "YouTube Data API daily quota exceeded."
                    : $"YouTube API error ({(int)response.StatusCode}). Check your API key.", new List<string>());
            }

            var payload = await response.Content.ReadFromJsonAsync<YouTubeSearchResponse>(cancellationToken: ct);
            var ids = payload?.Items?
                .Select(i => i.Id?.VideoId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .Distinct(StringComparer.Ordinal)
                .ToList() ?? new List<string>();

            return (true, false, string.Empty, ids);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "YouTube search.list request threw exception for query '{Query}'", query);
            return (false, false, "Could not reach YouTube API.", new List<string>());
        }
    }

    private async Task<List<YouTubeVideoItem>> FetchVideoDetailsAsync(
        List<string> videoIds,
        string apiKey,
        CancellationToken ct)
    {
        if (videoIds.Count == 0)
        {
            return new List<YouTubeVideoItem>();
        }

        var joinedIds = string.Join(",", videoIds.Take(50));
        var url = "https://www.googleapis.com/youtube/v3/videos"
            + "?part=snippet,contentDetails,status"
            + $"&id={Uri.EscapeDataString(joinedIds)}"
            + $"&key={Uri.EscapeDataString(apiKey)}";

        try
        {
            using var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("YouTube videos.list returned {StatusCode}", response.StatusCode);
                return new List<YouTubeVideoItem>();
            }

            var payload = await response.Content.ReadFromJsonAsync<YouTubeVideosResponse>(cancellationToken: ct);
            return payload?.Items ?? new List<YouTubeVideoItem>();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "YouTube videos.list request failed");
            return new List<YouTubeVideoItem>();
        }
    }

    private static YouTubeCandidateDto? EvaluateCandidate(
        YouTubeVideoItem video,
        string expectedTitle,
        string expectedArtist,
        int expectedDurationSeconds)
    {
        if (string.IsNullOrWhiteSpace(video.Id) || video.Snippet == null)
        {
            return null;
        }

        if (video.Status != null)
        {
            if (video.Status.Embeddable == false)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(video.Status.PrivacyStatus)
                && !string.Equals(video.Status.PrivacyStatus, "public", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }

        var durationSec = ParseIsoDurationSeconds(video.ContentDetails?.Duration);
        if (durationSec <= 0)
        {
            return null;
        }

        if (expectedDurationSeconds > 0)
        {
            if (Math.Abs(durationSec - expectedDurationSeconds) > MaxDurationDiffSeconds)
            {
                return null;
            }
        }
        else if (durationSec < 60 || durationSec > 900)
        {
            return null;
        }

        var rawTitle = WebUtility.HtmlDecode(video.Snippet.Title ?? string.Empty).Trim();
        var rawChannel = WebUtility.HtmlDecode(video.Snippet.ChannelTitle ?? string.Empty).Trim();

        if (!TrackMatchHelper.HasTitleMatch(expectedTitle, rawTitle))
        {
            return null;
        }

        if (!TrackMatchHelper.HasArtistMatch(expectedArtist, rawTitle, rawChannel))
        {
            return null;
        }

        if (TrackMatchHelper.HasBlockedKeyword(expectedTitle, rawTitle))
        {
            return null;
        }

        var normTitle = TrackMatchHelper.DecodeAndNormalize(rawTitle);
        var normChannel = TrackMatchHelper.DecodeAndNormalize(rawChannel);
        var normArtist = TrackMatchHelper.DecodeAndNormalize(expectedArtist);
        var score = 0;

        if (rawChannel.EndsWith("- Topic", StringComparison.OrdinalIgnoreCase))
        {
            score += 70;
        }

        if (TrackMatchHelper.ContainsPhrase(normTitle, "official audio"))
        {
            score += 60;
        }
        else if (TrackMatchHelper.ContainsPhrase(normTitle, "official music video")
            || TrackMatchHelper.ContainsPhrase(normTitle, "official video"))
        {
            score += 38;
        }
        else if (TrackMatchHelper.ContainsPhrase(normTitle, "official visualizer")
            || TrackMatchHelper.ContainsPhrase(normTitle, "visualizer"))
        {
            score += 28;
        }
        else if (TrackMatchHelper.ContainsPhrase(normTitle, "audio"))
        {
            score += 25;
        }
        else if (TrackMatchHelper.ContainsPhrase(normTitle, "lyric video")
            || TrackMatchHelper.ContainsPhrase(normTitle, "lyrics"))
        {
            score += 20;
        }

        if (TrackMatchHelper.ContainsPhrase(normTitle, "official"))
        {
            score += 15;
        }

        if (!string.IsNullOrEmpty(normArtist) && TrackMatchHelper.ContainsPhrase(normChannel, normArtist))
        {
            score += 45;
        }

        if (expectedDurationSeconds > 0)
        {
            var diff = Math.Abs(durationSec - expectedDurationSeconds);
            if (diff <= 5)
            {
                score += 55;
            }
            else if (diff <= 15)
            {
                score += 38;
            }
            else if (diff <= 30)
            {
                score += 18;
            }
        }

        var blockedCount = video.ContentDetails?.RegionRestriction?.Blocked?.Count ?? 0;
        if (blockedCount > 40)
        {
            score -= 25;
        }

        return new YouTubeCandidateDto
        {
            VideoId = video.Id,
            Title = rawTitle,
            Channel = rawChannel,
            Duration = durationSec,
            Score = score
        };
    }

    private static int ParseIsoDurationSeconds(string? isoDuration)
    {
        if (string.IsNullOrWhiteSpace(isoDuration))
        {
            return 0;
        }

        try
        {
            var ts = XmlConvert.ToTimeSpan(isoDuration);
            return (int)Math.Round(ts.TotalSeconds);
        }
        catch
        {
            return 0;
        }
    }

    private static string BuildCacheKey(string artist, string title, int expectedDurationSeconds)
    {
        return $"{TrackMatchHelper.DecodeAndNormalize(artist)}|{TrackMatchHelper.DecodeAndNormalize(title)}|{Math.Max(0, expectedDurationSeconds)}";
    }

    private async Task EnsureCacheLoadedAsync(CancellationToken ct)
    {
        if (_cacheLoaded)
        {
            return;
        }

        await CacheIoLock.WaitAsync(ct);
        try
        {
            if (_cacheLoaded)
            {
                return;
            }

            if (File.Exists(_cacheFilePath))
            {
                var json = await File.ReadAllTextAsync(_cacheFilePath, ct);
                var data = JsonSerializer.Deserialize<Dictionary<string, CacheEntry>>(json);
                if (data != null)
                {
                    var now = DateTimeOffset.UtcNow;
                    foreach (var kv in data)
                    {
                        if (kv.Value.ExpiresAt > now && kv.Value.Candidates.Count > 0)
                        {
                            MemoryCache[kv.Key] = kv.Value;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load track resolve cache from {Path}", _cacheFilePath);
        }
        finally
        {
            _cacheLoaded = true;
            CacheIoLock.Release();
        }
    }

    private async Task PersistCacheAsync(CancellationToken ct)
    {
        await CacheIoLock.WaitAsync(ct);
        try
        {
            var dir = Path.GetDirectoryName(_cacheFilePath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var now = DateTimeOffset.UtcNow;
            var toSave = MemoryCache
                .Where(kv => kv.Value.ExpiresAt > now && kv.Value.Candidates.Count > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value);

            var json = JsonSerializer.Serialize(toSave, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_cacheFilePath, json, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not persist track resolve cache to {Path}", _cacheFilePath);
        }
        finally
        {
            CacheIoLock.Release();
        }
    }

    private sealed class CacheEntry
    {
        public List<YouTubeCandidateDto> Candidates { get; set; } = new();
        public DateTimeOffset ExpiresAt { get; set; }
    }

    private sealed class YouTubeSearchResponse
    {
        [JsonPropertyName("items")]
        public List<YouTubeSearchItem>? Items { get; set; }
    }

    private sealed class YouTubeSearchItem
    {
        [JsonPropertyName("id")]
        public YouTubeSearchId? Id { get; set; }
    }

    private sealed class YouTubeSearchId
    {
        [JsonPropertyName("videoId")]
        public string? VideoId { get; set; }
    }

    private sealed class YouTubeVideosResponse
    {
        [JsonPropertyName("items")]
        public List<YouTubeVideoItem>? Items { get; set; }
    }

    private sealed class YouTubeVideoItem
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("snippet")]
        public YouTubeSnippet? Snippet { get; set; }

        [JsonPropertyName("contentDetails")]
        public YouTubeContentDetails? ContentDetails { get; set; }

        [JsonPropertyName("status")]
        public YouTubeStatus? Status { get; set; }
    }

    private sealed class YouTubeSnippet
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("channelTitle")]
        public string? ChannelTitle { get; set; }
    }

    private sealed class YouTubeContentDetails
    {
        [JsonPropertyName("duration")]
        public string? Duration { get; set; }

        [JsonPropertyName("regionRestriction")]
        public YouTubeRegionRestriction? RegionRestriction { get; set; }
    }

    private sealed class YouTubeRegionRestriction
    {
        [JsonPropertyName("blocked")]
        public List<string>? Blocked { get; set; }
    }

    private sealed class YouTubeStatus
    {
        [JsonPropertyName("embeddable")]
        public bool? Embeddable { get; set; }

        [JsonPropertyName("privacyStatus")]
        public string? PrivacyStatus { get; set; }
    }
}