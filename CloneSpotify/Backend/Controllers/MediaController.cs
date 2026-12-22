using CloneSpotify.Data;
using CloneSpotify.Models;
using CloneSpotify.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.Controllers
{
    public class MediaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MediaController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Playlist(int id)
        {
            var playlist = await _context.Playlists
                .Include(p => p.Owner)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Artist)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Album)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (playlist == null)
            {
                return NotFound();
            }

            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var likedIds = await GetLikedTrackIdsAsync(userId);
            var userPlaylists = await GetUserPlaylistsAsync(userId);

            var orderedItems = playlist.PlaylistTracks
                .Where(pt => pt.Track != null)
                .OrderBy(pt => pt.OrderIndex)
                .ThenBy(pt => pt.AddedAt)
                .ToList();

            var rows = orderedItems.Select((pt, index) => new PlaylistTrackRowViewModel
            {
                RowNumber = index + 1,
                Track = MapTrack(pt.Track!, likedIds),
                AddedDateLabel = pt.AddedAt.ToString("MMM d, yyyy"),
                PlayCount = pt.Track!.PlayCount
            }).ToList();

            var totalSeconds = rows.Sum(r => r.Track.Duration);
            var existingIds = rows.Select(r => r.Track.Id).ToHashSet();

            var suggested = await _context.Tracks
                .Include(t => t.Artist)
                .Include(t => t.Album)
                .Where(t => !existingIds.Contains(t.Id))
                .OrderByDescending(t => t.PlayCount)
                .Take(6)
                .ToListAsync();

            var vm = new PlaylistDetailViewModel
            {
                Id = playlist.Id,
                Title = playlist.Title,
                Description = playlist.Description,
                CoverUrl = string.IsNullOrWhiteSpace(playlist.CoverUrl)
                    ? "https://picsum.photos/seed/playlist-default/400/400"
                    : playlist.CoverUrl,
                AccentColorHex = string.IsNullOrWhiteSpace(playlist.AccentColorHex) ? "#2D46B9" : playlist.AccentColorHex,
                OwnerName = playlist.IsEditorial
                    ? "Spotify"
                    : (playlist.Owner?.DisplayName ?? playlist.Owner?.UserName ?? "Listener"),
                IsLikedSongs = false,
                IsOwnedByCurrentUser = !string.IsNullOrEmpty(userId) && playlist.OwnerId == userId,
                TotalDurationLabel = FormatTotalDuration(totalSeconds),
                Tracks = rows,
                SuggestedTracks = suggested.Select(t => MapTrack(t, likedIds)).ToList(),
                UserPlaylists = userPlaylists
            };

            return View("Playlist", vm);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> LikedSongs()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var likedRecords = await _context.UserLikedTracks
                .Include(x => x.Track)
                    .ThenInclude(t => t!.Artist)
                .Include(x => x.Track)
                    .ThenInclude(t => t!.Album)
                .Where(x => x.UserId == user.Id && x.Track != null)
                .OrderByDescending(x => x.LikedAt)
                .ToListAsync();

            var likedIds = likedRecords.Select(x => x.TrackId).ToHashSet();
            var userPlaylists = await GetUserPlaylistsAsync(user.Id);

            var rows = likedRecords.Select((item, index) => new PlaylistTrackRowViewModel
            {
                RowNumber = index + 1,
                Track = MapTrack(item.Track!, likedIds),
                AddedDateLabel = item.LikedAt.ToString("MMM d, yyyy"),
                PlayCount = item.Track!.PlayCount
            }).ToList();

            var suggested = await _context.Tracks
                .Include(t => t.Artist)
                .Include(t => t.Album)
                .Where(t => !likedIds.Contains(t.Id))
                .OrderByDescending(t => t.PlayCount)
                .Take(6)
                .ToListAsync();

            var vm = new PlaylistDetailViewModel
            {
                Id = 0,
                Title = "Liked Songs",
                Description = "Your favorite tracks saved in one place.",
                AccentColorHex = "#5038A0",
                OwnerName = string.IsNullOrWhiteSpace(user.DisplayName) ? (user.UserName ?? "Listener") : user.DisplayName,
                IsLikedSongs = true,
                IsOwnedByCurrentUser = false,
                TotalDurationLabel = FormatTotalDuration(rows.Sum(r => r.Track.Duration)),
                Tracks = rows,
                SuggestedTracks = suggested.Select(t => MapTrack(t, likedIds)).ToList(),
                UserPlaylists = userPlaylists
            };

            return View("Playlist", vm);
        }

        [HttpGet]
        public async Task<IActionResult> Album(int id)
        {
            var album = await _context.Albums
                .Include(a => a.Artist)
                .Include(a => a.Tracks)
                    .ThenInclude(t => t.Artist)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (album == null)
            {
                return NotFound();
            }

            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var likedIds = await GetLikedTrackIdsAsync(userId);
            var userPlaylists = await GetUserPlaylistsAsync(userId);

            var orderedTracks = album.Tracks
                .OrderBy(t => t.Id)
                .ToList();

            var rows = orderedTracks.Select((t, index) => new PlaylistTrackRowViewModel
            {
                RowNumber = index + 1,
                Track = MapTrack(t, likedIds),
                AddedDateLabel = album.ReleaseYear.ToString(),
                PlayCount = t.PlayCount
            }).ToList();

            var otherAlbums = await _context.Albums
                .Include(a => a.Artist)
                .Include(a => a.Tracks)
                .Where(a => a.ArtistId == album.ArtistId && a.Id != album.Id)
                .OrderByDescending(a => a.ReleaseYear)
                .Take(6)
                .ToListAsync();

            var vm = new AlbumDetailViewModel
            {
                Id = album.Id,
                Title = album.Title,
                CoverUrl = album.CoverUrl,
                AccentColorHex = string.IsNullOrWhiteSpace(album.AccentColorHex) ? "#3A3A3A" : album.AccentColorHex,
                ReleaseYear = album.ReleaseYear,
                AlbumType = album.AlbumType,
                ArtistId = album.ArtistId,
                ArtistName = album.Artist?.Name ?? "Artist",
                ArtistAvatarUrl = album.Artist?.AvatarUrl ?? album.CoverUrl,
                TotalDurationLabel = FormatTotalDuration(rows.Sum(r => r.Track.Duration)),
                Tracks = rows,
                MoreByArtist = otherAlbums.Select(a =>
                {
                    var first = a.Tracks.OrderBy(t => t.Id).FirstOrDefault();
                    return new AlbumCardViewModel
                    {
                        Id = a.Id,
                        Title = a.Title,
                        ArtistName = a.Artist?.Name ?? "Artist",
                        ArtistId = a.ArtistId,
                        CoverUrl = a.CoverUrl,
                        ReleaseYear = a.ReleaseYear,
                        AlbumType = a.AlbumType,
                        FirstTrack = first != null ? MapTrack(first, likedIds) : null
                    };
                }).ToList(),
                UserPlaylists = userPlaylists
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Artist(int id)
        {
            var artist = await _context.Artists
                .Include(a => a.Tracks)
                    .ThenInclude(t => t.Album)
                .Include(a => a.Albums)
                    .ThenInclude(al => al.Tracks)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (artist == null)
            {
                return NotFound();
            }

            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var likedIds = await GetLikedTrackIdsAsync(userId);
            var userPlaylists = await GetUserPlaylistsAsync(userId);

            var isFollowing = false;
            if (!string.IsNullOrEmpty(userId))
            {
                isFollowing = await _context.UserArtistFollows
                    .AnyAsync(f => f.UserId == userId && f.ArtistId == artist.Id);
            }

            var popular = artist.Tracks
                .OrderByDescending(t => t.PlayCount)
                .Take(10)
                .Select((t, index) => new PlaylistTrackRowViewModel
                {
                    RowNumber = index + 1,
                    Track = MapTrack(t, likedIds),
                    PlayCount = t.PlayCount
                })
                .ToList();

            var discography = artist.Albums
                .OrderByDescending(al => al.ReleaseYear)
                .Select(al =>
                {
                    var first = al.Tracks.OrderBy(t => t.Id).FirstOrDefault();
                    return new AlbumCardViewModel
                    {
                        Id = al.Id,
                        Title = al.Title,
                        ArtistName = artist.Name,
                        ArtistId = artist.Id,
                        CoverUrl = al.CoverUrl,
                        ReleaseYear = al.ReleaseYear,
                        AlbumType = al.AlbumType,
                        FirstTrack = first != null ? MapTrack(first, likedIds) : null
                    };
                })
                .ToList();

            var vm = new ArtistDetailViewModel
            {
                Id = artist.Id,
                Name = artist.Name,
                Bio = artist.Bio,
                Genre = artist.Genre,
                AvatarUrl = artist.AvatarUrl,
                BannerUrl = string.IsNullOrWhiteSpace(artist.BannerUrl) ? artist.AvatarUrl : artist.BannerUrl,
                MonthlyListeners = artist.MonthlyListeners,
                IsVerified = artist.IsVerified,
                IsFollowing = isFollowing,
                PopularTracks = popular,
                Discography = discography,
                UserPlaylists = userPlaylists
            };

            return View(vm);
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

        private static string FormatTotalDuration(int totalSeconds)
        {
            if (totalSeconds <= 0)
            {
                return "0 min";
            }

            var ts = TimeSpan.FromSeconds(totalSeconds);
            if (ts.TotalHours >= 1)
            {
                return $"{(int)ts.TotalHours} hr {ts.Minutes} min";
            }

            return $"{Math.Max(1, ts.Minutes)} min {ts.Seconds} sec";
        }
    }
}