using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CloneSpotify.Services;

public sealed class OnlineTrackDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = "Artist";
    public string Album { get; set; } = string.Empty;
    public string CoverUrl { get; set; } = string.Empty;
    public string PreviewUrl { get; set; } = string.Empty;
    public int Duration { get; set; }
    public bool IsExplicit { get; set; }
    public string Genre { get; set; } = string.Empty;
    public bool IsOnline { get; set; } = true;
}

internal static class TrackMatchHelper
{
    private static readonly Regex DecoratorParensRegex = new(
        @"\s*[\(\[][^\)\]]*(remaster|deluxe|bonus|explicit|clean|radio\s*edit|single\s*version|album\s*version|official|audio|video|lyric|lyrics|hd|4k|visualizer|feat\.?|ft\.?|with\s+)[^\)\]]*[\)\]]",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex DashRemasterRegex = new(
        @"\s*[-–—]\s*(?:\d{4}\s*)?(remaster(?:ed)?(?:\s*\d{4})?|single\s*version|radio\s*edit|album\s*version|explicit|clean)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ArtistSplitRegex = new(
        @"\s*(?:,|&|\bfeat\.?\b|\bft\.?\b|\bx\b)\s*",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] AlwaysBlockedPhrases =
    {
        "cover", "karaoke", "reaction", "tutorial", "lesson",
        "guitar tab", "drum cam", "bass tab", "backing track",
        "instrumental", "8d audio", "8d", "nightcore", "sped up",
        "slowed", "reverb", "1 hour", "10 hours", "hour loop",
        "mashup", "parody", "teaser", "trailer", "interview",
        "podcast", "review", "behind the scenes", "making of",
        "unplugged", "full album", "album stream", "megamix", "hour mix"
    };

    private static readonly string[] VariantBlockedPhrases =
    {
        "remix", "acoustic", "live at", "live in", "live from",
        "live on", "live", "concert", "festival", "demo",
        "bootleg", "flip", "phonk", "lofi", "lo fi", "piano"
    };

    public static string DecodeAndNormalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var decoded = WebUtility.HtmlDecode(input).ToLowerInvariant();
        var chars = new char[decoded.Length];
        var lastSpace = true;
        var idx = 0;

        foreach (var ch in decoded)
        {
            if (char.IsLetterOrDigit(ch))
            {
                chars[idx++] = ch;
                lastSpace = false;
            }
            else if (!lastSpace)
            {
                chars[idx++] = ' ';
                lastSpace = true;
            }
        }

        return new string(chars, 0, idx).Trim();
    }

    public static string StripTitleDecorators(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return string.Empty;
        }

        var stripped = WebUtility.HtmlDecode(title);
        stripped = DecoratorParensRegex.Replace(stripped, " ");
        stripped = DashRemasterRegex.Replace(stripped, " ");
        return stripped.Trim();
    }

    public static string[] Tokenize(string normalizedText)
    {
        if (string.IsNullOrWhiteSpace(normalizedText))
        {
            return Array.Empty<string>();
        }

        var all = normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var meaningful = all.Where(t => t.Length >= 2).Distinct(StringComparer.Ordinal).ToArray();
        return meaningful.Length > 0 ? meaningful : all.Distinct(StringComparer.Ordinal).ToArray();
    }

    public static bool ContainsPhrase(string normalizedHaystack, string phrase)
    {
        if (string.IsNullOrWhiteSpace(normalizedHaystack) || string.IsNullOrWhiteSpace(phrase))
        {
            return false;
        }

        return $" {normalizedHaystack} ".Contains($" {phrase} ", StringComparison.Ordinal);
    }

    public static bool HasTitleMatch(string expectedTitle, string candidateTitle)
    {
        var normCore = DecodeAndNormalize(StripTitleDecorators(expectedTitle));
        if (string.IsNullOrEmpty(normCore))
        {
            normCore = DecodeAndNormalize(expectedTitle);
        }

        var normCand = DecodeAndNormalize(candidateTitle);
        if (string.IsNullOrEmpty(normCore) || string.IsNullOrEmpty(normCand))
        {
            return false;
        }

        if (ContainsPhrase(normCand, normCore))
        {
            return true;
        }

        var coreTokens = Tokenize(normCore);
        if (coreTokens.Length == 0)
        {
            return false;
        }

        var candTokenSet = Tokenize(normCand).ToHashSet(StringComparer.Ordinal);
        return coreTokens.All(token => candTokenSet.Contains(token));
    }

    public static bool HasArtistMatch(string expectedArtist, string candidateTitle, string candidateChannelOrArtist)
    {
        var cleanArtistRaw = DecodeAndNormalize(expectedArtist);
        if (string.IsNullOrEmpty(cleanArtistRaw) || cleanArtistRaw is "artist" or "unknown artist")
        {
            return true;
        }

        var normTitle = DecodeAndNormalize(candidateTitle);
        var normChannel = DecodeAndNormalize(candidateChannelOrArtist);
        var combined = $"{normChannel} {normTitle}".Trim();
        var combinedCompact = combined.Replace(" ", string.Empty, StringComparison.Ordinal);

        if (ContainsPhrase(normChannel, cleanArtistRaw) || ContainsPhrase(normTitle, cleanArtistRaw))
        {
            return true;
        }

        var artistCompact = cleanArtistRaw.Replace(" ", string.Empty, StringComparison.Ordinal);
        if (artistCompact.Length >= 4 && combinedCompact.Contains(artistCompact, StringComparison.Ordinal))
        {
            return true;
        }

        // Для нескольких исполнителей ("Artist1, Artist2") проверяем главного
        var primaryArtistRaw = ArtistSplitRegex.Split(expectedArtist).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? expectedArtist;
        var normPrimary = DecodeAndNormalize(primaryArtistRaw);
        if (!string.IsNullOrEmpty(normPrimary))
        {
            if (ContainsPhrase(combined, normPrimary))
            {
                return true;
            }

            var primaryTokens = Tokenize(normPrimary);
            var combinedTokens = Tokenize(combined).ToHashSet(StringComparer.Ordinal);
            if (primaryTokens.Length > 0 && primaryTokens.All(t => combinedTokens.Contains(t)))
            {
                return true;
            }
        }

        return false;
    }

    public static bool HasBlockedKeyword(string expectedTitle, string candidateTitle)
    {
        var normExpected = DecodeAndNormalize(expectedTitle);
        var normCand = DecodeAndNormalize(candidateTitle);

        foreach (var phrase in AlwaysBlockedPhrases)
        {
            if (!ContainsPhrase(normExpected, phrase) && ContainsPhrase(normCand, phrase))
            {
                return true;
            }
        }

        foreach (var phrase in VariantBlockedPhrases)
        {
            if (!ContainsPhrase(normExpected, phrase) && ContainsPhrase(normCand, phrase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsSafeItunesPreviewUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttps
            && (uri.Host.EndsWith(".apple.com", StringComparison.OrdinalIgnoreCase)
                || uri.Host.Equals("apple.com", StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class ItunesSearchService
{
    private static readonly ConcurrentDictionary<string, (List<OnlineTrackDto> Tracks, DateTimeOffset ExpiresAt)> SearchCache = new();
    private readonly HttpClient _http;
    private readonly ILogger<ItunesSearchService> _logger;

    public ItunesSearchService(HttpClient http, ILogger<ItunesSearchService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<List<OnlineTrackDto>> SearchTracksAsync(
        string query,
        int limit = 15,
        CancellationToken ct = default)
    {
        var trimmed = (query ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return new List<OnlineTrackDto>();
        }

        var safeLimit = Math.Clamp(limit, 1, 25);
        var cacheKey = $"{trimmed.ToLowerInvariant()}|{safeLimit}";
        if (SearchCache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTimeOffset.UtcNow)
        {
            return new List<OnlineTrackDto>(cached.Tracks);
        }

        try
        {
            var url = $"https://itunes.apple.com/search?term={Uri.EscapeDataString(trimmed)}&media=music&entity=song&limit={safeLimit}";
            using var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("iTunes Search API returned {StatusCode} for query '{Query}'", response.StatusCode, trimmed);
                return new List<OnlineTrackDto>();
            }

            var payload = await response.Content.ReadFromJsonAsync<ItunesSearchResponse>(cancellationToken: ct);
            var tracks = new List<OnlineTrackDto>();

            if (payload?.Results != null)
            {
                foreach (var item in payload.Results)
                {
                    if (!string.Equals(item.Kind, "song", StringComparison.OrdinalIgnoreCase)
                        || string.IsNullOrWhiteSpace(item.TrackName)
                        || string.IsNullOrWhiteSpace(item.ArtistName)
                        || item.TrackId == null)
                    {
                        continue;
                    }

                    var durationSec = (int)Math.Round((item.TrackTimeMillis ?? 0) / 1000.0);
                    if (durationSec <= 0)
                    {
                        continue;
                    }

                    var cover = (item.ArtworkUrl100 ?? string.Empty)
                        .Replace("100x100bb", "600x600bb", StringComparison.OrdinalIgnoreCase);

                    var preview = TrackMatchHelper.IsSafeItunesPreviewUrl(item.PreviewUrl)
                        ? item.PreviewUrl!
                        : string.Empty;

                    tracks.Add(new OnlineTrackDto
                    {
                        Id = $"itunes-{item.TrackId.Value}",
                        Title = item.TrackName.Trim(),
                        Artist = item.ArtistName.Trim(),
                        Album = !string.IsNullOrWhiteSpace(item.CollectionName)
                            ? item.CollectionName.Trim()
                            : item.TrackName.Trim(),
                        CoverUrl = cover,
                        PreviewUrl = preview,
                        Duration = durationSec,
                        IsExplicit = string.Equals(item.TrackExplicitness, "explicit", StringComparison.OrdinalIgnoreCase),
                        Genre = item.PrimaryGenreName ?? string.Empty,
                        IsOnline = true
                    });
                }
            }

            if (SearchCache.Count > 200)
            {
                SearchCache.Clear();
            }

            SearchCache[cacheKey] = (tracks, DateTimeOffset.UtcNow.AddMinutes(15));
            return new List<OnlineTrackDto>(tracks);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "iTunes Search API request failed for '{Query}'", trimmed);
            return new List<OnlineTrackDto>();
        }
    }

    public async Task<OnlineTrackDto?> FindExactPreviewAsync(
        string title,
        string artist,
        int expectedDurationSeconds,
        CancellationToken ct = default)
    {
        var query = string.IsNullOrWhiteSpace(artist) ? title : $"{artist} {title}";
        var candidates = await SearchTracksAsync(query, limit: 15, ct: ct);

        OnlineTrackDto? best = null;
        var bestScore = int.MinValue;

        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate.PreviewUrl))
            {
                continue;
            }

            if (!TrackMatchHelper.HasTitleMatch(title, candidate.Title))
            {
                continue;
            }

            if (!TrackMatchHelper.HasArtistMatch(artist, candidate.Title, candidate.Artist))
            {
                continue;
            }

            if (expectedDurationSeconds > 0 && Math.Abs(candidate.Duration - expectedDurationSeconds) > 25)
            {
                continue;
            }

            var score = 0;
            if (string.Equals(TrackMatchHelper.DecodeAndNormalize(candidate.Title),
                              TrackMatchHelper.DecodeAndNormalize(TrackMatchHelper.StripTitleDecorators(title)),
                              StringComparison.Ordinal))
            {
                score += 60;
            }

            if (expectedDurationSeconds > 0)
            {
                score += Math.Max(0, 30 - Math.Abs(candidate.Duration - expectedDurationSeconds));
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }

    private sealed class ItunesSearchResponse
    {
        [JsonPropertyName("results")]
        public List<ItunesItem>? Results { get; set; }
    }

    private sealed class ItunesItem
    {
        [JsonPropertyName("kind")]
        public string? Kind { get; set; }

        [JsonPropertyName("trackId")]
        public long? TrackId { get; set; }

        [JsonPropertyName("trackName")]
        public string? TrackName { get; set; }

        [JsonPropertyName("artistName")]
        public string? ArtistName { get; set; }

        [JsonPropertyName("collectionName")]
        public string? CollectionName { get; set; }

        [JsonPropertyName("artworkUrl100")]
        public string? ArtworkUrl100 { get; set; }

        [JsonPropertyName("previewUrl")]
        public string? PreviewUrl { get; set; }

        [JsonPropertyName("trackTimeMillis")]
        public long? TrackTimeMillis { get; set; }

        [JsonPropertyName("trackExplicitness")]
        public string? TrackExplicitness { get; set; }

        [JsonPropertyName("primaryGenreName")]
        public string? PrimaryGenreName { get; set; }
    }
}