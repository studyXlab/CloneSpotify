using CloneSpotify.Data;
using CloneSpotify.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.Controllers
{
    public class LibraryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public LibraryController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ToggleLike(int trackId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var existing = await _context.UserLikedTracks
                .FirstOrDefaultAsync(x => x.UserId == userId && x.TrackId == trackId);

            bool liked;
            if (existing != null)
            {
                _context.UserLikedTracks.Remove(existing);
                liked = false;
            }
            else
            {
                var trackExists = await _context.Tracks.AnyAsync(t => t.Id == trackId);
                if (!trackExists)
                {
                    return NotFound();
                }

                _context.UserLikedTracks.Add(new UserLikedTrack
                {
                    UserId = userId,
                    TrackId = trackId,
                    LikedAt = DateTime.UtcNow
                });
                liked = true;
            }

            await _context.SaveChangesAsync();
            var count = await _context.UserLikedTracks.CountAsync(x => x.UserId == userId);
            return Json(new { liked, count });
        }

        [HttpGet]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> CreatePlaylist(string? title = null, string? description = null)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var userPlaylistCount = await _context.Playlists.CountAsync(p => p.OwnerId == userId);
            var playlistTitle = string.IsNullOrWhiteSpace(title)
                ? $"My Playlist #{userPlaylistCount + 1}"
                : title.Trim();

            var colors = new[] { "#1E3264", "#5038A0", "#148A08", "#8D67AB", "#BA5D07", "#0D73EC" };
            var chosenColor = colors[userPlaylistCount % colors.Length];

            var playlist = new Playlist
            {
                Title = playlistTitle,
                Description = string.IsNullOrWhiteSpace(description) ? "Custom playlist" : description.Trim(),
                CoverUrl = $"https://picsum.photos/seed/user-pl-{Guid.NewGuid():N}/400/400",
                OwnerId = userId,
                AccentColorHex = chosenColor,
                IsEditorial = false,
                CategorySlug = "user",
                CreatedAt = DateTime.UtcNow
            };

            _context.Playlists.Add(playlist);
            await _context.SaveChangesAsync();

            return RedirectToAction("Playlist", "Media", new { id = playlist.Id });
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UpdatePlaylist(int playlistId, string title, string? description)
        {
            var userId = _userManager.GetUserId(User);
            var playlist = await _context.Playlists
                .FirstOrDefaultAsync(p => p.Id == playlistId && p.OwnerId == userId);

            if (playlist == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(title))
            {
                playlist.Title = title.Trim();
            }
            playlist.Description = (description ?? string.Empty).Trim();

            await _context.SaveChangesAsync();
            return RedirectToAction("Playlist", "Media", new { id = playlist.Id });
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> DeletePlaylist(int playlistId)
        {
            var userId = _userManager.GetUserId(User);
            var playlist = await _context.Playlists
                .Include(p => p.PlaylistTracks)
                .FirstOrDefaultAsync(p => p.Id == playlistId && p.OwnerId == userId);

            if (playlist != null)
            {
                _context.PlaylistTracks.RemoveRange(playlist.PlaylistTracks);
                _context.Playlists.Remove(playlist);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> AddTrackToPlaylist(int playlistId, int trackId)
        {
            var userId = _userManager.GetUserId(User);
            var playlist = await _context.Playlists
                .Include(p => p.PlaylistTracks)
                .FirstOrDefaultAsync(p => p.Id == playlistId && p.OwnerId == userId);

            if (playlist == null)
            {
                return NotFound();
            }

            var alreadyExists = playlist.PlaylistTracks.Any(pt => pt.TrackId == trackId);
            if (!alreadyExists)
            {
                var nextOrder = playlist.PlaylistTracks.Any()
                    ? playlist.PlaylistTracks.Max(pt => pt.OrderIndex) + 1
                    : 1;

                _context.PlaylistTracks.Add(new PlaylistTrack
                {
                    PlaylistId = playlistId,
                    TrackId = trackId,
                    AddedAt = DateTime.UtcNow,
                    OrderIndex = nextOrder
                });
                await _context.SaveChangesAsync();
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { added = true, playlistTitle = playlist.Title });
            }

            return RedirectToAction("Playlist", "Media", new { id = playlistId });
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> RemoveTrackFromPlaylist(int playlistId, int trackId)
        {
            var userId = _userManager.GetUserId(User);
            var playlist = await _context.Playlists
                .FirstOrDefaultAsync(p => p.Id == playlistId && p.OwnerId == userId);

            if (playlist == null)
            {
                return NotFound();
            }

            var item = await _context.PlaylistTracks
                .FirstOrDefaultAsync(pt => pt.PlaylistId == playlistId && pt.TrackId == trackId);

            if (item != null)
            {
                _context.PlaylistTracks.Remove(item);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Playlist", "Media", new { id = playlistId });
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ToggleFollowArtist(int artistId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var existing = await _context.UserArtistFollows
                .FirstOrDefaultAsync(f => f.UserId == userId && f.ArtistId == artistId);

            bool following;
            if (existing != null)
            {
                _context.UserArtistFollows.Remove(existing);
                following = false;
            }
            else
            {
                var artistExists = await _context.Artists.AnyAsync(a => a.Id == artistId);
                if (!artistExists)
                {
                    return NotFound();
                }

                _context.UserArtistFollows.Add(new UserArtistFollow
                {
                    UserId = userId,
                    ArtistId = artistId,
                    FollowedAt = DateTime.UtcNow
                });
                following = true;
            }

            await _context.SaveChangesAsync();
            return Json(new { following });
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> RecordPlay(int trackId, string? contextTitle = null, string? contextType = null)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Ok();
            }

            var track = await _context.Tracks.FirstOrDefaultAsync(t => t.Id == trackId);
            if (track != null)
            {
                track.PlayCount += 1;
                _context.ListeningHistories.Add(new ListeningHistory
                {
                    UserId = userId,
                    TrackId = trackId,
                    ContextTitle = string.IsNullOrWhiteSpace(contextTitle) ? track.Title : contextTitle,
                    ContextType = string.IsNullOrWhiteSpace(contextType) ? "Playlist" : contextType,
                    PlayedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
            }

            return Ok();
        }
    }
}