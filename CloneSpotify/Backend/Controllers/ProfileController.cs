using CloneSpotify.Data;
using CloneSpotify.Models;
using CloneSpotify.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.ViewModels
{
    public class ProfilePlaylistCardDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public int TrackCount { get; set; }
        public string OwnerName { get; set; } = string.Empty;
    }

    public class ProfileViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = string.Empty;
        public int PublicPlaylistsCount { get; set; }
        public int FollowingCount { get; set; }
        public int LikedSongsCount { get; set; }
        public List<ProfilePlaylistCardDto> Playlists { get; set; } = new List<ProfilePlaylistCardDto>();
        public List<SearchArtistCardDto> TopArtists { get; set; } = new List<SearchArtistCardDto>();
        public List<SearchArtistCardDto> FollowingArtists { get; set; } = new List<SearchArtistCardDto>();
        public List<TrackPlayerDto> TopTracks { get; set; } = new List<TrackPlayerDto>();
        public List<UserPlaylistSummaryDto> UserPlaylists { get; set; } = new List<UserPlaylistSummaryDto>();
    }
}

namespace CloneSpotify.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        [HttpGet("/Profile")]
        [HttpGet("/Profile/Index")]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var displayName = !string.IsNullOrWhiteSpace(user.DisplayName)
                ? user.DisplayName
                : (user.UserName ?? "User");

            var userPlaylistsRaw = await _context.Playlists
                .Include(p => p.PlaylistTracks)
                .Where(p => p.OwnerId == user.Id)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var playlistCards = userPlaylistsRaw.Select(p => new ProfilePlaylistCardDto
            {
                Id = p.Id,
                Title = p.Title,
                Description = p.Description,
                CoverUrl = string.IsNullOrWhiteSpace(p.CoverUrl)
                    ? "https://picsum.photos/seed/profile-pl/400/400"
                    : p.CoverUrl,
                TrackCount = p.PlaylistTracks.Count,
                OwnerName = displayName
            }).ToList();

            var userPlaylistSummaries = userPlaylistsRaw.Select(p => new UserPlaylistSummaryDto
            {
                Id = p.Id,
                Title = p.Title
            }).ToList();

            var likedIdsList = await _context.UserLikedTracks
                .Where(x => x.UserId == user.Id)
                .Select(x => x.TrackId)
                .ToListAsync();
            var likedIds = likedIdsList.ToHashSet();

            var followedIdsList = await _context.UserArtistFollows
                .Where(x => x.UserId == user.Id)
                .Select(x => x.ArtistId)
                .ToListAsync();
            var followedIds = followedIdsList.ToHashSet();

            var followingArtists = await _context.Artists
                .Where(a => followedIds.Contains(a.Id))
                .OrderBy(a => a.Name)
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

            var topArtists = followingArtists.Take(6).ToList();
            if (topArtists.Count < 6)
            {
                var existingIds = topArtists.Select(a => a.Id).ToHashSet();
                var fillArtists = await _context.Artists
                    .Where(a => !existingIds.Contains(a.Id))
                    .OrderByDescending(a => a.MonthlyListeners)
                    .Take(6 - topArtists.Count)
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
                topArtists.AddRange(fillArtists);
            }

            var likedTracksRaw = await _context.Tracks
                .Include(t => t.Artist)
                .Include(t => t.Album)
                .Where(t => likedIds.Contains(t.Id))
                .OrderBy(t => t.Id)
                .Take(5)
                .ToListAsync();

            var topTracks = likedTracksRaw.Select(t => MapTrack(t, likedIds)).ToList();
            if (topTracks.Count < 5)
            {
                var existingTrackIds = topTracks.Select(t => t.Id).ToHashSet();
                var fillTracksRaw = await _context.Tracks
                    .Include(t => t.Artist)
                    .Include(t => t.Album)
                    .Where(t => !existingTrackIds.Contains(t.Id))
                    .OrderBy(t => t.Id)
                    .Take(5 - topTracks.Count)
                    .ToListAsync();
                topTracks.AddRange(fillTracksRaw.Select(t => MapTrack(t, likedIds)));
            }

            var vm = new ProfileViewModel
            {
                UserId = user.Id,
                DisplayName = displayName,
                Email = user.Email ?? string.Empty,
                AvatarUrl = user.AvatarUrl ?? string.Empty,
                PublicPlaylistsCount = playlistCards.Count,
                FollowingCount = followingArtists.Count,
                LikedSongsCount = likedIds.Count,
                Playlists = playlistCards,
                TopArtists = topArtists,
                FollowingArtists = followingArtists,
                TopTracks = topTracks,
                UserPlaylists = userPlaylistSummaries
            };

            return View("Index", vm);
        }

        [HttpPost("/Profile/Update")]
        public async Task<IActionResult> Update(string? displayName, IFormFile? avatarFile, bool removeAvatar = false)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!string.IsNullOrWhiteSpace(displayName))
            {
                var cleanName = displayName.Trim();
                user.DisplayName = cleanName.Length > 60 ? cleanName.Substring(0, 60) : cleanName;
            }

            if (removeAvatar)
            {
                user.AvatarUrl = string.Empty;
            }
            else if (avatarFile != null && avatarFile.Length > 0)
            {
                var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".jpg", ".jpeg", ".png", ".webp", ".gif"
                };

                var ext = Path.GetExtension(avatarFile.FileName);
                if (!string.IsNullOrWhiteSpace(ext) && allowedExtensions.Contains(ext))
                {
                    var webRoot = string.IsNullOrWhiteSpace(_environment.WebRootPath)
                        ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")
                        : _environment.WebRootPath;

                    var uploadsFolder = Path.Combine(webRoot, "uploads", "avatars");
                    Directory.CreateDirectory(uploadsFolder);

                    var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
                    var fullPath = Path.Combine(uploadsFolder, fileName);

                    await using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await avatarFile.CopyToAsync(stream);
                    }

                    user.AvatarUrl = $"/uploads/avatars/{fileName}";
                }
            }

            await _userManager.UpdateAsync(user);
            TempData["ProfileStatus"] = "Profile details updated.";
            return RedirectToAction(nameof(Index));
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