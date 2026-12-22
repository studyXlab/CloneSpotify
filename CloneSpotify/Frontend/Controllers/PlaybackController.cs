using CloneSpotify.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloneSpotify.Controllers;

public sealed class PlaybackController : Controller
{
    private readonly YouTubeTrackResolverService _youtube;
    private readonly ItunesSearchService _itunes;

    public PlaybackController(
        YouTubeTrackResolverService youtube,
        ItunesSearchService itunes)
    {
        _youtube = youtube;
        _itunes = itunes;
    }

    [HttpGet("/api/playback/status")]
    public IActionResult Status()
    {
        return Ok(new
        {
            youtubeConfigured = _youtube.IsApiKeyConfigured
        });
    }

    [HttpGet("/api/playback/search")]
    public async Task<IActionResult> Search(string? q = null, int limit = 15, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return Ok(new { tracks = Array.Empty<OnlineTrackDto>() });
        }

        var tracks = await _itunes.SearchTracksAsync(q, Math.Clamp(limit, 1, 25), ct);
        return Ok(new { tracks });
    }

    [HttpGet("/api/playback/resolve")]
    public async Task<IActionResult> Resolve(
        string? title = null,
        string? artist = null,
        int duration = 0,
        string? previewUrl = null,
        CancellationToken ct = default)
    {
        var cleanTitle = (title ?? string.Empty).Trim();
        var cleanArtist = (artist ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(cleanTitle))
        {
            return Ok(new
            {
                found = false,
                source = "none",
                isPreview = false,
                candidates = Array.Empty<YouTubeCandidateDto>(),
                previewUrl = string.Empty,
                previewDuration = 0,
                message = "Track title is empty."
            });
        }

        var safePreviewUrl = TrackMatchHelper.IsSafeItunesPreviewUrl(previewUrl)
            ? previewUrl!.Trim()
            : string.Empty;

        var ytResult = await _youtube.ResolveExactAsync(cleanTitle, cleanArtist, Math.Max(0, duration), ct);

        if (ytResult.Success && ytResult.Candidates.Count > 0)
        {
            return Ok(new
            {
                found = true,
                source = "youtube",
                isPreview = false,
                candidates = ytResult.Candidates,
                previewUrl = safePreviewUrl,
                previewDuration = string.IsNullOrEmpty(safePreviewUrl) ? 0 : 30,
                message = string.Empty
            });
        }

        // Если YouTube недоступен или нет встраиваемой полной версии — ищем ТОЛЬКО точное 30-секундное студийное превью
        if (string.IsNullOrEmpty(safePreviewUrl))
        {
            var exactPreview = await _itunes.FindExactPreviewAsync(cleanTitle, cleanArtist, Math.Max(0, duration), ct);
            if (exactPreview != null && !string.IsNullOrEmpty(exactPreview.PreviewUrl))
            {
                safePreviewUrl = exactPreview.PreviewUrl;
            }
        }

        if (!string.IsNullOrEmpty(safePreviewUrl))
        {
            var fallbackMsg = ytResult.Reason switch
            {
                "missing_api_key" => "Add YouTube:ApiKey in appsettings.json for full tracks. Playing exact 0:30 preview.",
                "quota_exceeded" => "YouTube API quota exceeded today. Playing exact 0:30 preview.",
                _ => "Exact YouTube version unavailable — playing exact 0:30 studio preview."
            };

            return Ok(new
            {
                found = true,
                source = "preview",
                isPreview = true,
                candidates = Array.Empty<YouTubeCandidateDto>(),
                previewUrl = safePreviewUrl,
                previewDuration = 30,
                message = fallbackMsg
            });
        }

        return Ok(new
        {
            found = false,
            source = "none",
            isPreview = false,
            candidates = Array.Empty<YouTubeCandidateDto>(),
            previewUrl = string.Empty,
            previewDuration = 0,
            message = string.IsNullOrWhiteSpace(ytResult.ErrorMessage)
                ? $"Exact track \"{cleanTitle}\" not found."
                : ytResult.ErrorMessage
        });
    }
}