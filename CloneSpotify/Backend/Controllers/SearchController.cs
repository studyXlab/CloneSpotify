using CloneSpotify.Data;
using CloneSpotify.Models;
using CloneSpotify.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.Controllers
{
    public class SearchController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SearchController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet("/Search")]
        [HttpGet("/Search/Index")]
        public async Task<IActionResult> Index(string? q = null, string? type = "all")
        {
            var query = (q ?? string.Empty).Trim();
            var normalizedFilter = string.IsNullOrWhiteSpace(type) ? "all" : type.Trim().ToLowerInvariant();
            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var likedIds = await GetLikedTrackIdsAsync(userId);
            var userPlaylists = await GetUserPlaylistsAsync(userId);

            var vm = new SearchIndexViewModel
            {
                Query = query,
                ActiveFilter = normalizedFilter,
                UserPlaylists = userPlaylists
            };

            if (string.IsNullOrWhiteSpace(query))
            {
                var categories = await _context.BrowseCategories
                    .Where(c => string.IsNullOrEmpty(c.ParentSlug))
                    .OrderBy(c => c.Id)
                    .ToListAsync();

                if (!categories.Any())
                {
                    categories = await _context.BrowseCategories.OrderBy(c => c.Id).ToListAsync();
                }

                vm.BrowseCategories = categories.Select(MapCategory).ToList();
                return View("Index", vm);
            }

            var term = query.ToLowerInvariant();
            var normQuery = NormalizeSearchText(query);

            var tracks = await _context.Tracks
                .Include(t => t.Artist)
                .Include(t => t.Album)
                .Where(t =>
                    t.Title.ToLower().Contains(term) ||
                    (t.Artist != null && t.Artist.Name.ToLower().Contains(term)) ||
                    (t.Album != null && t.Album.Title.ToLower().Contains(term)))
                .OrderByDescending(t => t.PlayCount)
                .Take(20)
                .ToListAsync();

            var artists = await _context.Artists
                .Where(a => a.Name.ToLower().Contains(term) || a.Genre.ToLower().Contains(term))
                .OrderByDescending(a => a.MonthlyListeners)
                .Take(12)
                .ToListAsync();

            var albums = await _context.Albums
                .Include(a => a.Artist)
                .Include(a => a.Tracks)
                    .ThenInclude(t => t.Artist)
                .Where(a => a.Title.ToLower().Contains(term) || (a.Artist != null && a.Artist.Name.ToLower().Contains(term)))
                .OrderByDescending(a => a.ReleaseYear)
                .Take(12)
                .ToListAsync();

            var playlists = await _context.Playlists
                .Include(p => p.Owner)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Artist)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Album)
                .Where(p => p.Title.ToLower().Contains(term) || (p.Description ?? string.Empty).ToLower().Contains(term))
                .OrderByDescending(p => p.IsEditorial)
                .ThenByDescending(p => p.CreatedAt)
                .Take(12)
                .ToListAsync();

            if (!string.IsNullOrEmpty(normQuery))
            {
                if (tracks.Count < 8)
                {
                    var existingTrackIds = tracks.Select(t => t.Id).ToHashSet();
                    var trackPool = await _context.Tracks
                        .Include(t => t.Artist)
                        .Include(t => t.Album)
                        .OrderByDescending(t => t.PlayCount)
                        .Take(500)
                        .ToListAsync();

                    var fuzzyTracks = trackPool
                        .Where(t => !existingTrackIds.Contains(t.Id))
                        .Select(t => new
                        {
                            Item = t,
                            Score = ScoreFuzzyMatch(
                                normQuery,
                                t.Title,
                                t.Artist?.Name ?? string.Empty,
                                t.Album?.Title ?? string.Empty,
                                $"{t.Title} {t.Artist?.Name ?? string.Empty}")
                        })
                        .Where(x => x.Score > 0)
                        .OrderByDescending(x => x.Score)
                        .ThenByDescending(x => x.Item.PlayCount)
                        .Take(20 - tracks.Count)
                        .Select(x => x.Item);

                    tracks.AddRange(fuzzyTracks);
                }

                if (artists.Count < 4)
                {
                    var existingArtistIds = artists.Select(a => a.Id).ToHashSet();
                    var artistPool = await _context.Artists
                        .OrderByDescending(a => a.MonthlyListeners)
                        .Take(300)
                        .ToListAsync();

                    var fuzzyArtists = artistPool
                        .Where(a => !existingArtistIds.Contains(a.Id))
                        .Select(a => new
                        {
                            Item = a,
                            Score = ScoreFuzzyMatch(normQuery, a.Name, a.Genre ?? string.Empty)
                        })
                        .Where(x => x.Score > 0)
                        .OrderByDescending(x => x.Score)
                        .ThenByDescending(x => x.Item.MonthlyListeners)
                        .Take(12 - artists.Count)
                        .Select(x => x.Item);

                    artists.AddRange(fuzzyArtists);
                }

                if (albums.Count < 4)
                {
                    var existingAlbumIds = albums.Select(a => a.Id).ToHashSet();
                    var albumPool = await _context.Albums
                        .Include(a => a.Artist)
                        .Include(a => a.Tracks)
                            .ThenInclude(t => t.Artist)
                        .OrderByDescending(a => a.ReleaseYear)
                        .Take(300)
                        .ToListAsync();

                    var fuzzyAlbums = albumPool
                        .Where(a => !existingAlbumIds.Contains(a.Id))
                        .Select(a => new
                        {
                            Item = a,
                            Score = ScoreFuzzyMatch(
                                normQuery,
                                a.Title,
                                a.Artist?.Name ?? string.Empty,
                                $"{a.Title} {a.Artist?.Name ?? string.Empty}")
                        })
                        .Where(x => x.Score > 0)
                        .OrderByDescending(x => x.Score)
                        .ThenByDescending(x => x.Item.ReleaseYear)
                        .Take(12 - albums.Count)
                        .Select(x => x.Item);

                    albums.AddRange(fuzzyAlbums);
                }

                if (playlists.Count < 4)
                {
                    var existingPlaylistIds = playlists.Select(p => p.Id).ToHashSet();
                    var playlistPool = await _context.Playlists
                        .Include(p => p.Owner)
                        .Include(p => p.PlaylistTracks)
                            .ThenInclude(pt => pt.Track)
                                .ThenInclude(t => t!.Artist)
                        .Include(p => p.PlaylistTracks)
                            .ThenInclude(pt => pt.Track)
                                .ThenInclude(t => t!.Album)
                        .OrderByDescending(p => p.IsEditorial)
                        .ThenByDescending(p => p.CreatedAt)
                        .Take(200)
                        .ToListAsync();

                    var fuzzyPlaylists = playlistPool
                        .Where(p => !existingPlaylistIds.Contains(p.Id))
                        .Select(p => new
                        {
                            Item = p,
                            Score = ScoreFuzzyMatch(normQuery, p.Title, p.Description ?? string.Empty)
                        })
                        .Where(x => x.Score > 0)
                        .OrderByDescending(x => x.Score)
                        .ThenByDescending(x => x.Item.IsEditorial)
                        .Take(12 - playlists.Count)
                        .Select(x => x.Item);

                    playlists.AddRange(fuzzyPlaylists);
                }
            }

            vm.Tracks = tracks.Select(t => MapTrack(t, likedIds)).ToList();
            vm.Artists = artists.Select(MapArtist).ToList();
            vm.Albums = albums.Select(a => MapAlbum(a, likedIds)).ToList();
            vm.Playlists = playlists.Select(p => MapPlaylist(p, likedIds)).ToList();

            var exactOrPrefixArtist = vm.Artists.FirstOrDefault(a =>
                a.Name.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                a.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase));

            if (exactOrPrefixArtist != null)
            {
                vm.TopResultType = "artist";
                vm.TopArtist = exactOrPrefixArtist;
            }
            else if (vm.Tracks.Any())
            {
                vm.TopResultType = "track";
                vm.TopTrack = vm.Tracks.First();
            }
            else if (vm.Artists.Any())
            {
                vm.TopResultType = "artist";
                vm.TopArtist = vm.Artists.First();
            }

            return View("Index", vm);
        }

        [HttpGet("/Search/Autocomplete")]
        public async Task<IActionResult> Autocomplete(string? q = null)
        {
            var query = (q ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(query))
            {
                return Content(string.Empty);
            }

            var term = query.ToLowerInvariant();
            var normQuery = NormalizeSearchText(query);
            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var likedIds = await GetLikedTrackIdsAsync(userId);

            var tracks = await _context.Tracks
                .Include(t => t.Artist)
                .Include(t => t.Album)
                .Where(t =>
                    t.Title.ToLower().Contains(term) ||
                    (t.Artist != null && t.Artist.Name.ToLower().Contains(term)))
                .OrderByDescending(t => t.PlayCount)
                .Take(4)
                .ToListAsync();

            var artists = await _context.Artists
                .Where(a => a.Name.ToLower().Contains(term) || a.Genre.ToLower().Contains(term))
                .OrderByDescending(a => a.MonthlyListeners)
                .Take(3)
                .ToListAsync();

            var albums = await _context.Albums
                .Include(a => a.Artist)
                .Include(a => a.Tracks)
                    .ThenInclude(t => t.Artist)
                .Where(a => a.Title.ToLower().Contains(term) || (a.Artist != null && a.Artist.Name.ToLower().Contains(term)))
                .OrderByDescending(a => a.ReleaseYear)
                .Take(3)
                .ToListAsync();

            var playlists = await _context.Playlists
                .Include(p => p.Owner)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Artist)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Album)
                .Where(p => p.Title.ToLower().Contains(term))
                .Take(3)
                .ToListAsync();

            if (!string.IsNullOrEmpty(normQuery))
            {
                if (tracks.Count < 4)
                {
                    var existingTrackIds = tracks.Select(t => t.Id).ToHashSet();
                    var trackPool = await _context.Tracks
                        .Include(t => t.Artist)
                        .Include(t => t.Album)
                        .OrderByDescending(t => t.PlayCount)
                        .Take(500)
                        .ToListAsync();

                    tracks.AddRange(trackPool
                        .Where(t => !existingTrackIds.Contains(t.Id))
                        .Select(t => new
                        {
                            Item = t,
                            Score = ScoreFuzzyMatch(
                                normQuery,
                                t.Title,
                                t.Artist?.Name ?? string.Empty,
                                $"{t.Title} {t.Artist?.Name ?? string.Empty}")
                        })
                        .Where(x => x.Score > 0)
                        .OrderByDescending(x => x.Score)
                        .ThenByDescending(x => x.Item.PlayCount)
                        .Take(4 - tracks.Count)
                        .Select(x => x.Item));
                }

                if (artists.Count < 3)
                {
                    var existingArtistIds = artists.Select(a => a.Id).ToHashSet();
                    var artistPool = await _context.Artists
                        .OrderByDescending(a => a.MonthlyListeners)
                        .Take(300)
                        .ToListAsync();

                    artists.AddRange(artistPool
                        .Where(a => !existingArtistIds.Contains(a.Id))
                        .Select(a => new
                        {
                            Item = a,
                            Score = ScoreFuzzyMatch(normQuery, a.Name, a.Genre ?? string.Empty)
                        })
                        .Where(x => x.Score > 0)
                        .OrderByDescending(x => x.Score)
                        .ThenByDescending(x => x.Item.MonthlyListeners)
                        .Take(3 - artists.Count)
                        .Select(x => x.Item));
                }

                if (albums.Count < 3)
                {
                    var existingAlbumIds = albums.Select(a => a.Id).ToHashSet();
                    var albumPool = await _context.Albums
                        .Include(a => a.Artist)
                        .Include(a => a.Tracks)
                            .ThenInclude(t => t.Artist)
                        .OrderByDescending(a => a.ReleaseYear)
                        .Take(300)
                        .ToListAsync();

                    albums.AddRange(albumPool
                        .Where(a => !existingAlbumIds.Contains(a.Id))
                        .Select(a => new
                        {
                            Item = a,
                            Score = ScoreFuzzyMatch(
                                normQuery,
                                a.Title,
                                a.Artist?.Name ?? string.Empty,
                                $"{a.Title} {a.Artist?.Name ?? string.Empty}")
                        })
                        .Where(x => x.Score > 0)
                        .OrderByDescending(x => x.Score)
                        .Take(3 - albums.Count)
                        .Select(x => x.Item));
                }

                if (playlists.Count < 3)
                {
                    var existingPlaylistIds = playlists.Select(p => p.Id).ToHashSet();
                    var playlistPool = await _context.Playlists
                        .Include(p => p.Owner)
                        .Include(p => p.PlaylistTracks)
                            .ThenInclude(pt => pt.Track)
                                .ThenInclude(t => t!.Artist)
                        .Include(p => p.PlaylistTracks)
                            .ThenInclude(pt => pt.Track)
                                .ThenInclude(t => t!.Album)
                        .OrderByDescending(p => p.IsEditorial)
                        .Take(200)
                        .ToListAsync();

                    playlists.AddRange(playlistPool
                        .Where(p => !existingPlaylistIds.Contains(p.Id))
                        .Select(p => new
                        {
                            Item = p,
                            Score = ScoreFuzzyMatch(normQuery, p.Title)
                        })
                        .Where(x => x.Score > 0)
                        .OrderByDescending(x => x.Score)
                        .Take(3 - playlists.Count)
                        .Select(x => x.Item));
                }
            }

            var vm = new SearchAutocompleteViewModel
            {
                Query = query,
                Tracks = tracks.Select(t => MapTrack(t, likedIds)).ToList(),
                Artists = artists.Select(MapArtist).ToList(),
                Albums = albums.Select(a => MapAlbum(a, likedIds)).ToList(),
                Playlists = playlists.Select(p => MapPlaylist(p, likedIds)).ToList()
            };

            vm.TopArtist = vm.Artists.FirstOrDefault(a => a.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase));
            vm.TopTrack = vm.Tracks.FirstOrDefault();

            return PartialView("_AutocompleteDropdown", vm);
        }

        [HttpGet("/Search/Browse")]
        public async Task<IActionResult> Browse()
        {
            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var likedIds = await GetLikedTrackIdsAsync(userId);

            var categories = await _context.BrowseCategories
                .Where(c => string.IsNullOrEmpty(c.ParentSlug))
                .OrderBy(c => c.Id)
                .ToListAsync();

            if (!categories.Any())
            {
                categories = await _context.BrowseCategories.OrderBy(c => c.Id).ToListAsync();
            }

            var featuredPlaylists = await _context.Playlists
                .Include(p => p.Owner)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Artist)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Album)
                .Where(p => p.IsEditorial)
                .OrderBy(p => p.Id)
                .Take(6)
                .ToListAsync();

            var vm = new BrowseViewModel
            {
                Categories = categories.Select(MapCategory).ToList(),
                FeaturedPlaylists = featuredPlaylists.Select(p => MapPlaylist(p, likedIds)).ToList()
            };

            return View("Browse", vm);
        }

        [HttpGet("/Search/Category/{slug?}")]
        public async Task<IActionResult> Category(string? slug = null)
        {
            if (string.IsNullOrWhiteSpace(slug))
            {
                return RedirectToAction("Browse");
            }

            var normalizedSlug = slug.Trim().ToLowerInvariant();
            var category = await _context.BrowseCategories
                .FirstOrDefaultAsync(c => c.Slug.ToLower() == normalizedSlug);

            if (category == null)
            {
                return NotFound();
            }

            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var likedIds = await GetLikedTrackIdsAsync(userId);

            BrowseCategoryDto? parentDto = null;
            var parentSlugRaw = category.ParentSlug;
            if (!string.IsNullOrWhiteSpace(parentSlugRaw))
            {
                var parentSlugLower = parentSlugRaw.ToLowerInvariant();
                var parent = await _context.BrowseCategories
                    .FirstOrDefaultAsync(c => c.Slug.ToLower() == parentSlugLower);
                if (parent != null)
                {
                    parentDto = MapCategory(parent);
                }
            }

            var subcategories = await _context.BrowseCategories
                .Where(c => c.ParentSlug != null && c.ParentSlug.ToLower() == normalizedSlug)
                .OrderBy(c => c.Id)
                .ToListAsync();

            var validSlugs = new HashSet<string> { normalizedSlug };
            foreach (var sub in subcategories)
            {
                validSlugs.Add(sub.Slug.ToLowerInvariant());
            }

            var playlists = await _context.Playlists
                .Include(p => p.Owner)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Artist)
                .Include(p => p.PlaylistTracks)
                    .ThenInclude(pt => pt.Track)
                        .ThenInclude(t => t!.Album)
                .Where(p => !string.IsNullOrEmpty(p.CategorySlug) && validSlugs.Contains(p.CategorySlug.ToLower()))
                .OrderByDescending(p => p.IsEditorial)
                .ThenBy(p => p.Id)
                .ToListAsync();

            if (!playlists.Any())
            {
                var titleTerm = category.Title.ToLowerInvariant();
                playlists = await _context.Playlists
                    .Include(p => p.Owner)
                    .Include(p => p.PlaylistTracks)
                        .ThenInclude(pt => pt.Track)
                            .ThenInclude(t => t!.Artist)
                    .Include(p => p.PlaylistTracks)
                        .ThenInclude(pt => pt.Track)
                            .ThenInclude(t => t!.Album)
                    .Where(p => p.IsEditorial && (p.Title.ToLower().Contains(titleTerm) || (p.Description ?? string.Empty).ToLower().Contains(titleTerm)))
                    .Take(6)
                    .ToListAsync();
            }

            if (!playlists.Any())
            {
                playlists = await _context.Playlists
                    .Include(p => p.Owner)
                    .Include(p => p.PlaylistTracks)
                        .ThenInclude(pt => pt.Track)
                            .ThenInclude(t => t!.Artist)
                    .Include(p => p.PlaylistTracks)
                        .ThenInclude(pt => pt.Track)
                            .ThenInclude(t => t!.Album)
                    .Where(p => p.IsEditorial)
                    .Take(6)
                    .ToListAsync();
            }

            var genreTerm = category.Title.ToLowerInvariant();
            var tracks = await _context.Tracks
                .Include(t => t.Artist)
                .Include(t => t.Album)
                .Where(t => t.Artist != null && !string.IsNullOrEmpty(t.Artist.Genre) && t.Artist.Genre.ToLower().Contains(genreTerm))
                .OrderByDescending(t => t.PlayCount)
                .Take(8)
                .ToListAsync();

            if (!tracks.Any())
            {
                tracks = await _context.Tracks
                    .Include(t => t.Artist)
                    .Include(t => t.Album)
                    .OrderByDescending(t => t.PlayCount)
                    .Take(6)
                    .ToListAsync();
            }

            var vm = new CategoryDetailViewModel
            {
                Category = MapCategory(category),
                ParentCategory = parentDto,
                Subcategories = subcategories.Select(MapCategory).ToList(),
                Playlists = playlists.Select(p => MapPlaylist(p, likedIds)).ToList(),
                FeaturedTracks = tracks.Select(t => MapTrack(t, likedIds)).ToList()
            };

            return View("Category", vm);
        }

        private static string NormalizeSearchText(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var lower = input.Trim().ToLowerInvariant();
            var buffer = new char[lower.Length];
            var idx = 0;
            var lastSpace = true;

            foreach (var ch in lower)
            {
                if (char.IsLetterOrDigit(ch))
                {
                    buffer[idx++] = ch;
                    lastSpace = false;
                }
                else if (!lastSpace)
                {
                    buffer[idx++] = ' ';
                    lastSpace = true;
                }
            }

            return new string(buffer, 0, idx).Trim();
        }

        private static int MaxEditDistanceForLength(int length)
        {
            if (length <= 3) return 0;
            if (length <= 5) return 1;
            if (length <= 8) return 2;
            return 3;
        }

        private static int DamerauLevenshteinDistance(string a, string b)
        {
            var n = a.Length;
            var m = b.Length;
            if (n == 0) return m;
            if (m == 0) return n;

            var d = new int[n + 1, m + 1];
            for (var i = 0; i <= n; i++) d[i, 0] = i;
            for (var j = 0; j <= m; j++) d[0, j] = j;

            for (var i = 1; i <= n; i++)
            {
                for (var j = 1; j <= m; j++)
                {
                    var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    var best = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost);

                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    {
                        best = Math.Min(best, d[i - 2, j - 2] + 1);
                    }

                    d[i, j] = best;
                }
            }

            return d[n, m];
        }

        private static int ScoreFuzzyMatch(string normQuery, params string[] fields)
        {
            if (string.IsNullOrEmpty(normQuery))
            {
                return 0;
            }

            var queryWords = normQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var queryMaxDist = MaxEditDistanceForLength(normQuery.Length);
            var bestScore = 0;

            foreach (var rawField in fields)
            {
                var normField = NormalizeSearchText(rawField);
                if (string.IsNullOrEmpty(normField))
                {
                    continue;
                }

                if (normField == normQuery)
                {
                    return 1000;
                }

                if (normField.StartsWith(normQuery, StringComparison.Ordinal))
                {
                    bestScore = Math.Max(bestScore, 920);
                    continue;
                }

                if (normField.Contains(normQuery, StringComparison.Ordinal))
                {
                    bestScore = Math.Max(bestScore, 850);
                    continue;
                }

                if (normQuery.Length >= 4 && Math.Abs(normField.Length - normQuery.Length) <= queryMaxDist)
                {
                    var dist = DamerauLevenshteinDistance(normQuery, normField);
                    var maxLen = Math.Max(normQuery.Length, normField.Length);
                    var similarity = 1.0 - (double)dist / maxLen;
                    if (dist <= queryMaxDist && similarity >= 0.68)
                    {
                        bestScore = Math.Max(bestScore, (int)Math.Round(similarity * 800));
                    }
                }

                var fieldWords = normField.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (fieldWords.Length == 0 || queryWords.Length == 0)
                {
                    continue;
                }

                var totalWordScore = 0.0;
                var matchedCount = 0;

                foreach (var qw in queryWords)
                {
                    var wordMaxDist = MaxEditDistanceForLength(qw.Length);
                    var bestWordSim = 0.0;

                    foreach (var fw in fieldWords)
                    {
                        if (fw == qw)
                        {
                            bestWordSim = 1.0;
                            break;
                        }

                        if (fw.StartsWith(qw, StringComparison.Ordinal))
                        {
                            bestWordSim = Math.Max(bestWordSim, 0.95);
                            continue;
                        }

                        if (qw.Length >= 3 && fw.Contains(qw, StringComparison.Ordinal))
                        {
                            bestWordSim = Math.Max(bestWordSim, 0.85);
                            continue;
                        }

                        if (qw.Length >= 4)
                        {
                            if (Math.Abs(fw.Length - qw.Length) <= wordMaxDist)
                            {
                                var wd = DamerauLevenshteinDistance(qw, fw);
                                var wMaxLen = Math.Max(qw.Length, fw.Length);
                                var wSim = 1.0 - (double)wd / wMaxLen;
                                if (wd <= wordMaxDist && wSim >= 0.72)
                                {
                                    bestWordSim = Math.Max(bestWordSim, wSim);
                                }
                            }

                            if (fw.Length > qw.Length + 1)
                            {
                                var prefix = fw.Substring(0, qw.Length);
                                var pd = DamerauLevenshteinDistance(qw, prefix);
                                var pSim = 1.0 - (double)pd / qw.Length;
                                if (pd <= wordMaxDist && pSim >= 0.78)
                                {
                                    bestWordSim = Math.Max(bestWordSim, pSim * 0.9);
                                }
                            }
                        }
                    }

                    if (bestWordSim > 0)
                    {
                        matchedCount++;
                        totalWordScore += bestWordSim;
                    }
                }

                var requiredMatches = queryWords.Length >= 3 ? queryWords.Length - 1 : queryWords.Length;
                if (matchedCount >= requiredMatches && matchedCount > 0)
                {
                    var avg = totalWordScore / queryWords.Length;
                    bestScore = Math.Max(bestScore, (int)Math.Round(avg * 750));
                }
            }

            return bestScore;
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

        private static SearchArtistCardDto MapArtist(Artist a)
        {
            return new SearchArtistCardDto
            {
                Id = a.Id,
                Name = a.Name,
                AvatarUrl = a.AvatarUrl,
                Genre = a.Genre,
                MonthlyListeners = a.MonthlyListeners,
                IsVerified = a.IsVerified
            };
        }

        private static SearchAlbumCardDto MapAlbum(Album a, HashSet<int> likedIds)
        {
            var first = a.Tracks.OrderBy(t => t.Id).FirstOrDefault();
            return new SearchAlbumCardDto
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
        }

        private static SearchPlaylistCardDto MapPlaylist(Playlist p, HashSet<int> likedIds)
        {
            var first = p.PlaylistTracks
                .Where(pt => pt.Track != null)
                .OrderBy(pt => pt.OrderIndex)
                .Select(pt => pt.Track!)
                .FirstOrDefault();

            return new SearchPlaylistCardDto
            {
                Id = p.Id,
                Title = p.Title,
                Description = p.Description,
                CoverUrl = string.IsNullOrWhiteSpace(p.CoverUrl)
                    ? "https://picsum.photos/seed/playlist-cover/400/400"
                    : p.CoverUrl,
                OwnerName = p.IsEditorial
                    ? "Spotify"
                    : (p.Owner?.DisplayName ?? p.Owner?.UserName ?? "Listener"),
                FirstTrack = first != null ? MapTrack(first, likedIds) : null
            };
        }

        private static BrowseCategoryDto MapCategory(BrowseCategory c)
        {
            return new BrowseCategoryDto
            {
                Id = c.Id,
                Slug = c.Slug,
                Title = c.Title,
                ColorHex = string.IsNullOrWhiteSpace(c.ColorHex) ? "#282828" : c.ColorHex,
                CoverUrl = c.CoverUrl,
                ParentSlug = c.ParentSlug,
                IsPodcastCategory = c.IsPodcastCategory
            };
        }
    }
}