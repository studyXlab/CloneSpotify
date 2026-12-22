using CloneSpotify.Data;
using CloneSpotify.Models;
using CloneSpotify.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.ViewModels
{
    public class WhatsNewItemDto
    {
        public string ItemType { get; set; } = "Album";
        public int TargetId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public int? ArtistId { get; set; }
        public string ArtistName { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public string DateLabel { get; set; } = string.Empty;
        public int TrackCount { get; set; }
        public bool IsFromFollowedArtist { get; set; }
        public bool IsPodcast { get; set; }
        public TrackPlayerDto? PrimaryTrack { get; set; }
        public List<TrackPlayerDto> QueueTracks { get; set; } = new List<TrackPlayerDto>();
    }

    public class WhatsNewViewModel
    {
        public string ActiveFilter { get; set; } = "all";
        public bool IsAuthenticated { get; set; }
        public int FollowedArtistsCount { get; set; }
        public List<WhatsNewItemDto> Items { get; set; } = new List<WhatsNewItemDto>();
        public List<SearchArtistCardDto> SuggestedArtists { get; set; } = new List<SearchArtistCardDto>();
        public List<UserPlaylistSummaryDto> UserPlaylists { get; set; } = new List<UserPlaylistSummaryDto>();
    }
}

namespace CloneSpotify.Controllers
{
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet("/Notifications")]
        [HttpGet("/Notifications/Index")]
        public async Task<IActionResult> Index(string? filter = "all")
        {
            var normalizedFilter = string.IsNullOrWhiteSpace(filter) ? "all" : filter.Trim().ToLowerInvariant();
            var isAuthenticated = User.Identity?.IsAuthenticated == true;
            var userId = isAuthenticated ? _userManager.GetUserId(User) : null;

            var likedIds = await GetLikedTrackIdsAsync(userId);
            var userPlaylists = await GetUserPlaylistsAsync(userId);
            var followedArtistIds = await GetFollowedArtistIdsAsync(userId);

            var albums = await _context.Albums
                .Include(a => a.Artist)
                .Include(a => a.Tracks)
                    .ThenInclude(t => t.Artist)
                .OrderByDescending(a => a.ReleaseYear)
                .ThenByDescending(a => a.Id)
                .Take(24)
                .ToListAsync();

            var feedItems = new List<WhatsNewItemDto>();

            foreach (var album in albums)
            {
                var orderedTracks = album.Tracks
                    .OrderBy(t => t.Id)
                    .Select(t => MapTrack(t, likedIds))
                    .ToList();

                var isPodcast = album.Artist != null &&
                                album.Artist.Genre.Contains("podcast", StringComparison.OrdinalIgnoreCase);

                var isFollowed = followedArtistIds.Contains(album.ArtistId);

                feedItems.Add(new WhatsNewItemDto
                {
                    ItemType = "Album",
                    TargetId = album.Id,
                    Title = album.Title,
                    Subtitle = $"{album.AlbumType} • {album.Tracks.Count} {(album.Tracks.Count == 1 ? "song" : "songs")}",
                    ArtistId = album.ArtistId,
                    ArtistName = album.Artist?.Name ?? "Artist",
                    CoverUrl = album.CoverUrl,
                    DateLabel = album.ReleaseYear.ToString(),
                    TrackCount = album.Tracks.Count,
                    IsFromFollowedArtist = isFollowed,
                    IsPodcast = isPodcast,
                    PrimaryTrack = orderedTracks.FirstOrDefault(),
                    QueueTracks = orderedTracks
                });
            }

            var editorialPlaylists = await _context.Playlists
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Artist)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Album)
                .Where(p => p.IsEditorial)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(10)
                .ToListAsync();

            foreach (var pl in editorialPlaylists)
            {
                var playlistTracks = pl.PlaylistTracks
                    .Where(pt => pt.Track != null)
                    .OrderBy(pt => pt.OrderIndex)
                    .Select(pt => MapTrack(pt.Track!, likedIds))
                    .ToList();

                var isPodcast = pl.CategorySlug.Contains("podcast", StringComparison.OrdinalIgnoreCase) ||
                                pl.Title.Contains("podcast", StringComparison.OrdinalIgnoreCase);

                feedItems.Add(new WhatsNewItemDto
                {
                    ItemType = "Playlist",
                    TargetId = pl.Id,
                    Title = pl.Title,
                    Subtitle = string.IsNullOrWhiteSpace(pl.Description) ? "Spotify Editorial Update" : pl.Description,
                    ArtistId = null,
                    ArtistName = "Spotify",
                    CoverUrl = string.IsNullOrWhiteSpace(pl.CoverUrl)
                        ? "https://picsum.photos/seed/whatsnew-pl/400/400"
                        : pl.CoverUrl,
                    DateLabel = pl.CreatedAt.ToString("MMM d, yyyy"),
                    TrackCount = playlistTracks.Count,
                    IsFromFollowedArtist = false,
                    IsPodcast = isPodcast,
                    PrimaryTrack = playlistTracks.FirstOrDefault(),
                    QueueTracks = playlistTracks
                });
            }

            var orderedFeed = feedItems
                .OrderByDescending(i => i.IsFromFollowedArtist)
                .ThenBy(i => i.ItemType == "Album" ? 0 : 1)
                .ThenByDescending(i => i.TargetId)
                .ToList();

            IEnumerable<WhatsNewItemDto> filteredFeed = orderedFeed;
            if (normalizedFilter == "music")
            {
                filteredFeed = orderedFeed.Where(i => !i.IsPodcast);
            }
            else if (normalizedFilter == "podcasts")
            {
                filteredFeed = orderedFeed.Where(i => i.IsPodcast);
            }
            else if (normalizedFilter == "following")
            {
                filteredFeed = orderedFeed.Where(i => i.IsFromFollowedArtist);
            }

            var suggestedArtists = await _context.Artists
                .Where(a => !followedArtistIds.Contains(a.Id))
                .OrderByDescending(a => a.MonthlyListeners)
                .Take(6)
                .Select(a => new SearchArtistCardDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    AvatarUrl = a.AvatarUrl,
                    Genre = a.Genre,
                    MonthlyListeners = a.MonthlyListeners,
                    IsVerified = a.IsVerified
                })
                .ToListAsync();

            var vm = new WhatsNewViewModel
            {
                ActiveFilter = normalizedFilter,
                IsAuthenticated = isAuthenticated,
                FollowedArtistsCount = followedArtistIds.Count,
                Items = filteredFeed.ToList(),
                SuggestedArtists = suggestedArtists,
                UserPlaylists = userPlaylists
            };

            return View("Index", vm);
        }

        private async Task<HashSet<int>> GetLikedTrackIdsAsync(string? userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new HashSet<int>();
            }

            var ids = await _context.UserLikedTracks
                .Where(x => x.UserId == userId)
                .Select(x => x.TrackId)
                .ToListAsync();
            return ids.ToHashSet();
        }

        private async Task<HashSet<int>> GetFollowedArtistIdsAsync(string? userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new HashSet<int>();
            }

            var ids = await _context.UserArtistFollows
                .Where(x => x.UserId == userId)
                .Select(x => x.ArtistId)
                .ToListAsync();
            return ids.ToHashSet();
        }

        private async Task<List<UserPlaylistSummaryDto>> GetUserPlaylistsAsync(string? userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new List<UserPlaylistSummaryDto>();
            }

            return await _context.Playlists
                .Where(p => p.OwnerId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new UserPlaylistSummaryDto
                {
                    Id = p.Id,
                    Title = p.Title
                })
                .ToListAsync();
        }

        private static TrackPlayerDto MapTrack(Track t, HashSet<int> likedIds)
        {
            return new TrackPlayerDto
            {
                Id = t.Id,
                Title = t.Title,
                Artist = t.Artist?.Name ?? "Artist",
                ArtistId = t.ArtistId,
                Album = t.Album?.Title ?? t.Title,
                AlbumId = t.AlbumId,
                CoverUrl = t.CoverUrl,
                AudioUrl = t.AudioUrl,
                Duration = t.DurationSeconds,
                Lyrics = t.LyricsText,
                Credits = t.CreditsText,
                IsLiked = likedIds.Contains(t.Id),
                IsExplicit = t.IsExplicit
            };
        }
    }
}