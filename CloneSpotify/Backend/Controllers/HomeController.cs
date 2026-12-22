using System.Diagnostics;
using CloneSpotify.Data;
using CloneSpotify.Models;
using CloneSpotify.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string filter = "all")
        {
            var isAuth = User.Identity?.IsAuthenticated == true;
            var userId = isAuth ? _userManager.GetUserId(User) : null;

            var likedTrackIds = new HashSet<int>();
            if (!string.IsNullOrEmpty(userId))
            {
                var ids = await _context.UserLikedTracks
                    .Where(x => x.UserId == userId)
                    .Select(x => x.TrackId)
                    .ToListAsync();
                likedTrackIds = ids.ToHashSet();
            }

            var tracks = await _context.Tracks
                .Include(t => t.Artist)
                .Include(t => t.Album)
                .OrderByDescending(t => t.PlayCount)
                .ToListAsync();

            var trackDtos = tracks.Select(t => MapTrack(t, likedTrackIds)).ToList();

            var artists = await _context.Artists
                .Include(a => a.Tracks)
                .OrderByDescending(a => a.MonthlyListeners)
                .ToListAsync();

            var artistCards = artists.Select(a =>
            {
                var topTrack = tracks.FirstOrDefault(t => t.ArtistId == a.Id);
                return new ArtistCardViewModel
                {
                    Id = a.Id,
                    Name = a.Name,
                    AvatarUrl = a.AvatarUrl,
                    TopTrack = topTrack != null ? MapTrack(topTrack, likedTrackIds) : null
                };
            }).ToList();

            var albums = await _context.Albums
                .Include(a => a.Artist)
                .Include(a => a.Tracks)
                .OrderByDescending(a => a.ReleaseYear)
                .ToListAsync();

            var albumCards = albums.Select(a =>
            {
                var firstTrack = tracks.FirstOrDefault(t => t.AlbumId == a.Id);
                return new AlbumCardViewModel
                {
                    Id = a.Id,
                    Title = a.Title,
                    ArtistName = a.Artist?.Name ?? "Artist",
                    ArtistId = a.ArtistId,
                    CoverUrl = a.CoverUrl,
                    ReleaseYear = a.ReleaseYear,
                    AlbumType = a.AlbumType,
                    FirstTrack = firstTrack != null ? MapTrack(firstTrack, likedTrackIds) : null
                };
            }).ToList();

            var playlists = await _context.Playlists
                .Include(p => p.PlaylistTracks)
                .ThenInclude(pt => pt.Track)
                .ThenInclude(t => t!.Artist)
                .Where(p => p.IsEditorial)
                .ToListAsync();

            var radioCards = playlists
                .Where(p => p.CategorySlug != "comedy")
                .Select(p =>
                {
                    var firstPt = p.PlaylistTracks.OrderBy(x => x.OrderIndex).FirstOrDefault()?.Track;
                    return new PlaylistCardViewModel
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Description = p.Description,
                        CoverUrl = p.CoverUrl,
                        FirstTrack = firstPt != null ? MapTrack(firstPt, likedTrackIds) : null
                    };
                }).ToList();

            var podcastCards = playlists
                .Where(p => p.CategorySlug == "comedy" || p.CategorySlug == "made-for-you")
                .Select(p =>
                {
                    var firstPt = p.PlaylistTracks.OrderBy(x => x.OrderIndex).FirstOrDefault()?.Track;
                    return new PlaylistCardViewModel
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Description = p.Description,
                        CoverUrl = p.CoverUrl,
                        FirstTrack = firstPt != null ? MapTrack(firstPt, likedTrackIds) : null
                    };
                }).ToList();

            var seedArtist = artists.FirstOrDefault();
            if (!string.IsNullOrEmpty(userId))
            {
                var followed = await _context.UserArtistFollows
                    .Include(f => f.Artist)
                    .Where(f => f.UserId == userId && f.Artist != null)
                    .OrderByDescending(f => f.FollowedAt)
                    .Select(f => f.Artist!)
                    .FirstOrDefaultAsync();
                if (followed != null)
                {
                    seedArtist = followed;
                }
            }

            var quickAccess = new List<QuickAccessItemViewModel>();
            if (isAuth)
            {
                var firstLiked = trackDtos.FirstOrDefault(t => t.IsLiked) ?? trackDtos.FirstOrDefault();
                quickAccess.Add(new QuickAccessItemViewModel
                {
                    Title = "Liked Songs",
                    LinkUrl = "/Media/LikedSongs",
                    IsLikedSongs = true,
                    FirstTrack = firstLiked
                });

                foreach (var r in radioCards.Take(3))
                {
                    quickAccess.Add(new QuickAccessItemViewModel
                    {
                        Title = r.Title,
                        CoverUrl = r.CoverUrl,
                        LinkUrl = $"/Media/Playlist/{r.Id}",
                        FirstTrack = r.FirstTrack
                    });
                }

                foreach (var al in albumCards.Take(2))
                {
                    quickAccess.Add(new QuickAccessItemViewModel
                    {
                        Title = al.Title,
                        CoverUrl = al.CoverUrl,
                        LinkUrl = $"/Media/Album/{al.Id}",
                        FirstTrack = al.FirstTrack
                    });
                }
            }

            var viewModel = new HomeIndexViewModel
            {
                IsAuthenticated = isAuth,
                ActiveFilter = string.IsNullOrWhiteSpace(filter) ? "all" : filter.ToLower(),
                SeedArtistId = seedArtist?.Id ?? 1,
                SeedArtistName = seedArtist?.Name ?? "Slipknot",
                SeedArtistAvatarUrl = seedArtist?.AvatarUrl ?? "https://picsum.photos/seed/slipknot-artist/400/400",
                QuickAccessItems = quickAccess,
                TrendingTracks = trackDtos.Take(7).ToList(),
                PopularArtists = artistCards.Take(7).ToList(),
                PopularAlbums = albumCards.Take(7).ToList(),
                PopularRadio = radioCards,
                PodcastPlaylists = podcastCards,
                MoreLikeAlbums = albumCards.Take(6).ToList()
            };

            return View(viewModel);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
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