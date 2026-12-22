using CloneSpotify.Data;
using CloneSpotify.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CloneSpotify.Controllers
{
    [ApiController]
    [Route("api/mix")]
    public class MixController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly HttpClient _http = CreateHttpClient();
        private static readonly ConcurrentDictionary<string, CachedMix> _cache = new();
        private static readonly ConcurrentDictionary<string, CachedItunesResult> _itunesCache = new();
        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan ItunesCacheTtl = TimeSpan.FromMinutes(30);

        private static readonly Regex BracketsRegex = new(@"\s*[\(\[].*?[\)\]]\s*", RegexOptions.Compiled);
        private static readonly Regex DashSuffixRegex = new(@"\s+-\s+(?:\d{4}\s+)?(?:remaster|remastered|live|acoustic|instrumental|radio edit|edit|demo|mono|stereo|single|album|version|bonus|deluxe|explicit|clean|dirty|extended|anniversary|special|reissue|mix).*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex FeatRegex = new(@"\s+(?:feat\.?|ft\.?|featuring)\s+.*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex NonAlphaNumRegex = new(@"[^\p{L}\p{N}\s]+", RegexOptions.Compiled);
        private static readonly Regex MultiSpaceRegex = new(@"\s+", RegexOptions.Compiled);

        private static readonly string[] BlockedVersionTerms =
        {
            "karaoke", "tribute", "lullaby", "8-bit", "8 bit", "ringtone",
            "music box", "in the style of", "made famous by", "cover version",
            "backing track", "soundalike", "piano version", "workout remix"
        };

        private static readonly GenreCluster[] Clusters =
        {
            new GenreCluster(
                key: "metal",
                displayGenres: new[] { "Metal", "Hard Rock", "Rock" },
                matchKeywords: new[] { "metal", "nu metal", "heavy metal", "groove metal", "thrash", "metalcore", "deathcore", "death metal", "black metal", "industrial", "hard rock", "alt-metal", "slipknot" },
                allowedResultKeywords: new[] { "metal", "hard rock", "rock", "alternative", "punk", "grunge", "industrial", "heavy" },
                seedArtists: new[]
                {
                    "Slipknot", "Korn", "System of a Down", "Metallica", "Deftones",
                    "Disturbed", "Avenged Sevenfold", "Pantera", "Tool", "Linkin Park",
                    "Rammstein", "Lamb of God", "Slayer", "Megadeth", "Gojira",
                    "Breaking Benjamin", "Three Days Grace", "Iron Maiden",
                    "Bring Me the Horizon", "Stone Sour", "Mudvayne", "Rob Zombie",
                    "Rage Against the Machine", "Alice in Chains", "Trivium",
                    "Bullet for My Valentine", "Sepultura", "Five Finger Death Punch"
                }
            ),
            new GenreCluster(
                key: "rock",
                displayGenres: new[] { "Rock", "Alternative", "Hard Rock" },
                matchKeywords: new[] { "rock", "alternative", "indie rock", "punk", "grunge", "classic rock", "post-punk", "emo", "garage", "britpop" },
                allowedResultKeywords: new[] { "rock", "alternative", "punk", "grunge", "metal", "indie", "hard rock", "classic rock" },
                seedArtists: new[]
                {
                    "Foo Fighters", "Nirvana", "Green Day", "Red Hot Chili Peppers",
                    "Queens of the Stone Age", "Soundgarden", "Muse", "Radiohead",
                    "Arctic Monkeys", "Pearl Jam", "The Killers", "Blink-182",
                    "Led Zeppelin", "AC/DC", "Pink Floyd", "Audioslave",
                    "Paramore", "My Chemical Romance", "The Strokes", "Royal Blood"
                }
            ),
            new GenreCluster(
                key: "electronic",
                displayGenres: new[] { "Electronic", "Dance", "House" },
                matchKeywords: new[] { "electronic", "dance", "house", "techno", "trance", "edm", "dubstep", "drum and bass", "dnb", "electro", "synthwave", "french house", "electronica" },
                allowedResultKeywords: new[] { "electronic", "dance", "house", "techno", "trance", "edm", "electro", "indie" },
                seedArtists: new[]
                {
                    "Daft Punk", "Justice", "The Chemical Brothers", "The Prodigy",
                    "deadmau5", "Disclosure", "Kavinsky", "Moderat", "Fatboy Slim",
                    "Calvin Harris", "Moby", "Gesaffelstein", "Aphex Twin",
                    "Fred again..", "RÜFÜS DU SOL", "Eric Prydz", "Skrillex", "Pendulum"
                }
            ),
            new GenreCluster(
                key: "hiphop",
                displayGenres: new[] { "Hip-Hop", "Rap", "Trap" },
                matchKeywords: new[] { "hip-hop", "hip hop", "rap", "trap", "drill", "boom bap", "grime", "gangsta" },
                allowedResultKeywords: new[] { "hip-hop", "hip hop", "rap", "trap", "r&b", "soul", "urban" },
                seedArtists: new[]
                {
                    "Eminem", "Kendrick Lamar", "Kanye West", "Travis Scott", "Drake",
                    "J. Cole", "Nas", "2Pac", "Dr. Dre", "Snoop Dogg", "Wu-Tang Clan",
                    "OutKast", "50 Cent", "A$AP Rocky", "Future", "Metro Boomin"
                }
            ),
            new GenreCluster(
                key: "pop",
                displayGenres: new[] { "Pop", "Synth-Pop", "Dance Pop" },
                matchKeywords: new[] { "pop", "synth-pop", "synthpop", "electropop", "k-pop", "j-pop", "indie pop", "teen pop" },
                allowedResultKeywords: new[] { "pop", "dance", "electronic", "r&b", "indie", "alternative" },
                seedArtists: new[]
                {
                    "The Weeknd", "Dua Lipa", "Taylor Swift", "Billie Eilish", "Bruno Mars",
                    "Harry Styles", "Ariana Grande", "Lady Gaga", "Sabrina Carpenter",
                    "Charli xcx", "Coldplay", "Imagine Dragons", "Tame Impala", "Lorde"
                }
            ),
            new GenreCluster(
                key: "rnb",
                displayGenres: new[] { "R&B", "Soul", "Funk" },
                matchKeywords: new[] { "r&b", "rnb", "soul", "funk", "neo soul", "motown" },
                allowedResultKeywords: new[] { "r&b", "soul", "funk", "hip-hop", "pop", "jazz" },
                seedArtists: new[]
                {
                    "Frank Ocean", "SZA", "Daniel Caesar", "Alicia Keys", "Usher",
                    "Anderson .Paak", "Steve Lacy", "Marvin Gaye", "Stevie Wonder",
                    "D'Angelo", "Erykah Badu", "Jamiroquai", "Bruno Mars", "Childish Gambino"
                }
            ),
            new GenreCluster(
                key: "jazz",
                displayGenres: new[] { "Jazz", "Blues", "Fusion" },
                matchKeywords: new[] { "jazz", "blues", "swing", "bebop", "bossa nova", "fusion" },
                allowedResultKeywords: new[] { "jazz", "blues", "soul", "swing", "instrumental", "fusion" },
                seedArtists: new[]
                {
                    "Miles Davis", "John Coltrane", "Bill Evans", "Chet Baker",
                    "Dave Brubeck", "Herbie Hancock", "B.B. King", "Stevie Ray Vaughan",
                    "Gary Moore", "Robert Glasper", "Kamasi Washington", "Norah Jones"
                }
            ),
            new GenreCluster(
                key: "classical",
                displayGenres: new[] { "Classical", "Soundtrack", "Ambient" },
                matchKeywords: new[] { "classical", "orchestra", "symphony", "piano", "soundtrack", "score", "ambient", "neoclassical" },
                allowedResultKeywords: new[] { "classical", "soundtrack", "score", "ambient", "instrumental", "new age" },
                seedArtists: new[]
                {
                    "Hans Zimmer", "Ludovico Einaudi", "Max Richter", "Ramin Djawadi",
                    "John Williams", "Yann Tiersen", "Ólafur Arnalds", "Howard Shore",
                    "Ludwig van Beethoven", "Frédéric Chopin", "Wolfgang Amadeus Mozart"
                }
            ),
            new GenreCluster(
                key: "country",
                displayGenres: new[] { "Country", "Folk", "Americana" },
                matchKeywords: new[] { "country", "folk", "americana", "bluegrass", "acoustic", "singer-songwriter" },
                allowedResultKeywords: new[] { "country", "folk", "americana", "singer", "rock", "acoustic" },
                seedArtists: new[]
                {
                    "Johnny Cash", "Chris Stapleton", "Zach Bryan", "Luke Combs",
                    "Bob Dylan", "Fleet Foxes", "Hozier", "The Lumineers",
                    "Noah Kahan", "Willie Nelson", "Mumford & Sons"
                }
            ),
            new GenreCluster(
                key: "latin",
                displayGenres: new[] { "Latin", "Reggaeton", "Urbano" },
                matchKeywords: new[] { "latin", "reggaeton", "salsa", "bachata", "urbano", "flamenco" },
                allowedResultKeywords: new[] { "latin", "reggaeton", "urbano", "pop", "dance" },
                seedArtists: new[]
                {
                    "Bad Bunny", "J Balvin", "Rosalía", "Shakira", "Daddy Yankee",
                    "Karol G", "Rauw Alejandro", "Peso Pluma", "Ozuna", "Maluma"
                }
            ),
            new GenreCluster(
                key: "reggae",
                displayGenres: new[] { "Reggae", "Dub", "Ska" },
                matchKeywords: new[] { "reggae", "dub", "ska", "dancehall", "roots" },
                allowedResultKeywords: new[] { "reggae", "dub", "ska", "dancehall", "rock" },
                seedArtists: new[]
                {
                    "Bob Marley", "Peter Tosh", "Sublime", "Damian Marley",
                    "Chronixx", "Protoje", "Stick Figure", "The Specials"
                }
            )
        };

        public MixController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private static HttpClient CreateHttpClient()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };
            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(10)
            };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "CloneSpotify/1.0 (+https://localhost)");
            return client;
        }

        [HttpGet("for-track")]
        public async Task<IActionResult> ForTrack(
            [FromQuery] string? title = null,
            [FromQuery] string? artist = null,
            [FromQuery] int? trackId = null,
            [FromQuery] int limit = 50,
            [FromQuery] bool refresh = false)
        {
            var clampedLimit = Math.Clamp(limit, 20, 50);
            var cleanTitle = (title ?? string.Empty).Trim();
            var cleanArtist = (artist ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(cleanTitle) && (!trackId.HasValue || trackId.GetValueOrDefault() <= 0))
            {
                return BadRequest(new { message = "title or trackId is required." });
            }

            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var likedIds = await GetLikedTrackIdsAsync(userId);

            var localCandidates = await _context.Tracks
                .Include(t => t.Artist)
                .Include(t => t.Album)
                .OrderByDescending(t => t.PlayCount)
                .Take(300)
                .ToListAsync();

            Track? seedDbTrack = null;
            if (trackId is int parsedTrackId && parsedTrackId > 0)
            {
                seedDbTrack = await _context.Tracks
                    .Include(t => t.Artist)
                    .Include(t => t.Album)
                    .FirstOrDefaultAsync(t => t.Id == parsedTrackId);
            }

            if (seedDbTrack == null && !string.IsNullOrWhiteSpace(cleanTitle))
            {
                var lowerTitle = cleanTitle.ToLowerInvariant();
                var lowerArtist = cleanArtist.ToLowerInvariant();
                seedDbTrack = await _context.Tracks
                    .Include(t => t.Artist)
                    .Include(t => t.Album)
                    .Where(t => t.Title.ToLower() == lowerTitle &&
                                (string.IsNullOrEmpty(lowerArtist) || (t.Artist != null && t.Artist.Name.ToLower().Contains(lowerArtist))))
                    .FirstOrDefaultAsync();
            }

            if (seedDbTrack == null && !string.IsNullOrWhiteSpace(cleanTitle))
            {
                var normQuery = NormalizeSimple(cleanTitle);
                if (normQuery.Length >= 3)
                {
                    seedDbTrack = localCandidates.FirstOrDefault(t =>
                    {
                        var normTrackTitle = NormalizeSimple(t.Title);
                        var normTrackArtist = NormalizeSimple(t.Artist?.Name);
                        if (string.IsNullOrEmpty(normTrackTitle))
                        {
                            return false;
                        }
                        if (normQuery == normTrackTitle)
                        {
                            return true;
                        }
                        if (normTrackTitle.Length >= 3 && !string.IsNullOrEmpty(normTrackArtist) &&
                            normQuery.Contains(normTrackTitle, StringComparison.Ordinal) &&
                            normQuery.Contains(normTrackArtist, StringComparison.Ordinal))
                        {
                            return true;
                        }
                        return false;
                    });
                }
            }

            if (seedDbTrack != null)
            {
                cleanTitle = seedDbTrack.Title;
                if (string.IsNullOrWhiteSpace(cleanArtist))
                {
                    cleanArtist = seedDbTrack.Artist?.Name ?? string.Empty;
                }
            }

            var cacheKey = $"{NormalizeSimple(cleanArtist)}|{NormalizeSimple(cleanTitle)}|{clampedLimit}";
            if (!refresh && !string.IsNullOrWhiteSpace(cleanArtist) &&
                _cache.TryGetValue(cacheKey, out var cached) &&
                cached.ExpiresAtUtc > DateTime.UtcNow)
            {
                return Ok(WithRefreshedLikes(cached.Response, likedIds));
            }

            var detectedGenres = new List<string>();
            if (seedDbTrack?.Artist != null && !string.IsNullOrWhiteSpace(seedDbTrack.Artist.Genre))
            {
                detectedGenres.Add(seedDbTrack.Artist.Genre.Trim());
            }

            var seedLookupTerm = string.IsNullOrWhiteSpace(cleanArtist) ? cleanTitle : $"{cleanArtist} {cleanTitle}";
            var seedOnlineMatches = await SearchItunesSongsAsync(seedLookupTerm, 10);
            var normBaseQuery = NormalizeBaseTitle(cleanTitle);
            var bestSeedOnline = seedOnlineMatches.FirstOrDefault(x =>
                !string.IsNullOrEmpty(normBaseQuery) &&
                (NormalizeBaseTitle(x.Title).Contains(normBaseQuery, StringComparison.Ordinal) ||
                 normBaseQuery.Contains(NormalizeBaseTitle(x.Title), StringComparison.Ordinal)))
                ?? seedOnlineMatches.FirstOrDefault();

            if (seedDbTrack == null && bestSeedOnline == null && !string.IsNullOrWhiteSpace(cleanTitle))
            {
                var normQuery = NormalizeSimple(cleanTitle);
                if (normQuery.Length >= 4)
                {
                    seedDbTrack = localCandidates
                        .Select(t => new { Track = t, Dist = DamerauLevenshteinDistance(normQuery, NormalizeSimple(t.Title)) })
                        .Where(x => x.Dist <= MaxEditDistanceForLength(normQuery.Length))
                        .OrderBy(x => x.Dist)
                        .ThenByDescending(x => x.Track.PlayCount)
                        .Select(x => x.Track)
                        .FirstOrDefault();

                    if (seedDbTrack != null)
                    {
                        cleanTitle = seedDbTrack.Title;
                        cleanArtist = seedDbTrack.Artist?.Name ?? cleanArtist;
                        if (seedDbTrack.Artist != null && !string.IsNullOrWhiteSpace(seedDbTrack.Artist.Genre))
                        {
                            detectedGenres.Add(seedDbTrack.Artist.Genre.Trim());
                        }
                    }
                }
            }

            if (bestSeedOnline != null)
            {
                if (!string.IsNullOrWhiteSpace(bestSeedOnline.Genre))
                {
                    detectedGenres.Add(bestSeedOnline.Genre.Trim());
                }
                if (seedDbTrack == null)
                {
                    if (string.IsNullOrWhiteSpace(cleanArtist) && !string.IsNullOrWhiteSpace(bestSeedOnline.Artist))
                    {
                        cleanArtist = bestSeedOnline.Artist.Trim();
                    }
                    if (!string.IsNullOrWhiteSpace(bestSeedOnline.Title))
                    {
                        cleanTitle = bestSeedOnline.Title.Trim();
                    }
                }
            }

            cacheKey = $"{NormalizeSimple(cleanArtist)}|{NormalizeSimple(cleanTitle)}|{clampedLimit}";
            if (!refresh && _cache.TryGetValue(cacheKey, out var cachedAfterSeed) && cachedAfterSeed.ExpiresAtUtc > DateTime.UtcNow)
            {
                return Ok(WithRefreshedLikes(cachedAfterSeed.Response, likedIds));
            }

            var cluster = ResolveCluster(detectedGenres, cleanArtist, cleanTitle);
            var primaryGenre = detectedGenres.FirstOrDefault(g => !string.IsNullOrWhiteSpace(g))
                               ?? (cluster?.DisplayGenres.FirstOrDefault() ?? "Mix");

            var displayGenres = cluster != null
                ? cluster.DisplayGenres.ToList()
                : detectedGenres
                    .Where(g => !string.IsNullOrWhiteSpace(g))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(3)
                    .ToList();

            if (!displayGenres.Any())
            {
                displayGenres.Add(primaryGenre);
            }

            var seedDto = seedDbTrack != null
                ? MapDbTrack(seedDbTrack, likedIds, primaryGenre)
                : (bestSeedOnline != null
                    ? CloneTrack(bestSeedOnline, primaryGenre)
                    : new MixTrackDto
                    {
                        Id = $"seed-{NormalizeSimple(cleanArtist)}-{NormalizeSimple(cleanTitle)}",
                        LocalId = 0,
                        Title = cleanTitle,
                        Artist = string.IsNullOrWhiteSpace(cleanArtist) ? "Artist" : cleanArtist,
                        Genre = primaryGenre,
                        IsOnline = true
                    });

            var rawPool = new List<MixTrackDto>();
            var unfilteredOnlinePool = new List<MixTrackDto>(seedOnlineMatches);
            var allLocalMapped = new List<MixTrackDto>();

            var localGenreKeywords = cluster != null
                ? cluster.AllowedResultKeywords
                : SplitGenreKeywords(primaryGenre);

            foreach (var lt in localCandidates)
            {
                var ltArtist = lt.Artist?.Name ?? string.Empty;
                var ltGenre = lt.Artist?.Genre ?? string.Empty;
                var mappedLocal = MapDbTrack(lt, likedIds, string.IsNullOrWhiteSpace(ltGenre) ? primaryGenre : ltGenre);
                allLocalMapped.Add(mappedLocal);

                var isSameArtist = !string.IsNullOrWhiteSpace(cleanArtist) &&
                                   ltArtist.Equals(cleanArtist, StringComparison.OrdinalIgnoreCase);
                var isGenreMatch = MatchesAnyKeyword(ltGenre, localGenreKeywords);

                if (isSameArtist || isGenreMatch)
                {
                    rawPool.Add(mappedLocal);
                }
            }

            var rng = refresh ? new Random() : new Random(cacheKey.GetHashCode() ^ DateTime.UtcNow.DayOfYear);
            var queryTerms = new List<string>();
            var queriedTermsSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddQueryTerm(string term)
            {
                var trimmed = term.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed) && queriedTermsSet.Add(trimmed))
                {
                    queryTerms.Add(trimmed);
                }
            }

            if (!string.IsNullOrWhiteSpace(cleanArtist))
            {
                AddQueryTerm(cleanArtist);
            }

            if (cluster != null)
            {
                var pickedArtists = cluster.SeedArtists
                    .Where(a => !a.Equals(cleanArtist, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(_ => rng.Next())
                    .Take(5)
                    .ToList();
                foreach (var a in pickedArtists)
                {
                    AddQueryTerm(a);
                }
            }
            else if (!string.IsNullOrWhiteSpace(primaryGenre) && !primaryGenre.Equals("Mix", StringComparison.OrdinalIgnoreCase))
            {
                AddQueryTerm(primaryGenre);
                AddQueryTerm($"{primaryGenre} hits");
            }

            var allowedKeywords = cluster != null
                ? cluster.AllowedResultKeywords
                : SplitGenreKeywords(primaryGenre);

            var fetchResults = await Task.WhenAll(queryTerms.Take(6).Select(term => SearchItunesSongsAsync(term, 25)));
            foreach (var batch in fetchResults)
            {
                foreach (var item in batch)
                {
                    unfilteredOnlinePool.Add(item);
                    var isSeedArtist = !string.IsNullOrWhiteSpace(cleanArtist) &&
                                       item.Artist.Equals(cleanArtist, StringComparison.OrdinalIgnoreCase);
                    var isKnownClusterArtist = cluster != null &&
                                               cluster.SeedArtists.Any(a => a.Equals(item.Artist, StringComparison.OrdinalIgnoreCase));

                    if (isSeedArtist || isKnownClusterArtist || !allowedKeywords.Any() || MatchesAnyKeyword(item.Genre, allowedKeywords))
                    {
                        rawPool.Add(item);
                    }
                }
            }

            var finalTracks = BuildBalancedMix(seedDto, rawPool, clampedLimit, rng);

            if (finalTracks.Count < Math.Min(30, clampedLimit))
            {
                var extraTerms = new List<string>();
                if (cluster != null)
                {
                    extraTerms.AddRange(cluster.SeedArtists
                        .Where(a => !queriedTermsSet.Contains(a))
                        .OrderBy(_ => rng.Next())
                        .Take(4));
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(primaryGenre) && !primaryGenre.Equals("Mix", StringComparison.OrdinalIgnoreCase))
                    {
                        extraTerms.Add($"best {primaryGenre}");
                        extraTerms.Add($"{primaryGenre} essentials");
                    }
                }

                if (extraTerms.Any())
                {
                    var extraBatches = await Task.WhenAll(extraTerms.Select(term => SearchItunesSongsAsync(term, 25)));
                    foreach (var batch in extraBatches)
                    {
                        foreach (var item in batch)
                        {
                            unfilteredOnlinePool.Add(item);
                            if (cluster == null || !allowedKeywords.Any() || MatchesAnyKeyword(item.Genre, allowedKeywords) ||
                                cluster.SeedArtists.Any(a => a.Equals(item.Artist, StringComparison.OrdinalIgnoreCase)))
                            {
                                rawPool.Add(item);
                            }
                        }
                    }

                    finalTracks = BuildBalancedMix(seedDto, rawPool, clampedLimit, rng);
                }
            }

            if (finalTracks.Count < 20)
            {
                var relaxedPool = new List<MixTrackDto>(rawPool);
                relaxedPool.AddRange(unfilteredOnlinePool);
                finalTracks = BuildBalancedMix(seedDto, relaxedPool, clampedLimit, rng);
            }

            if (finalTracks.Count < 20)
            {
                var localFallbackPool = new List<MixTrackDto>(rawPool);
                localFallbackPool.AddRange(unfilteredOnlinePool);
                localFallbackPool.AddRange(allLocalMapped);
                finalTracks = BuildBalancedMix(seedDto, localFallbackPool, clampedLimit, rng);
            }

            var response = new MixResponseDto
            {
                Title = $"{seedDto.Title} Mix",
                Subtitle = string.Join(" • ", displayGenres),
                SeedTitle = seedDto.Title,
                SeedArtist = seedDto.Artist,
                PrimaryGenre = primaryGenre,
                Genres = displayGenres,
                Total = finalTracks.Count,
                Tracks = finalTracks
            };

            if (finalTracks.Count >= 20)
            {
                _cache[cacheKey] = new CachedMix(response, DateTime.UtcNow.Add(CacheTtl));
            }

            return Ok(response);
        }

        private static MixResponseDto WithRefreshedLikes(MixResponseDto src, HashSet<int> likedIds)
        {
            var refreshed = src.Tracks.Select(t => new MixTrackDto
            {
                Id = t.Id,
                LocalId = t.LocalId,
                Title = t.Title,
                Artist = t.Artist,
                ArtistId = t.ArtistId,
                Album = t.Album,
                AlbumId = t.AlbumId,
                CoverUrl = t.CoverUrl,
                AudioUrl = t.AudioUrl,
                PreviewUrl = t.PreviewUrl,
                Duration = t.Duration,
                Lyrics = t.Lyrics,
                Credits = t.Credits,
                Genre = t.Genre,
                IsLiked = t.LocalId > 0 && likedIds.Contains(t.LocalId),
                IsOnline = t.IsOnline,
                IsExplicit = t.IsExplicit
            }).ToList();

            return new MixResponseDto
            {
                Title = src.Title,
                Subtitle = src.Subtitle,
                SeedTitle = src.SeedTitle,
                SeedArtist = src.SeedArtist,
                PrimaryGenre = src.PrimaryGenre,
                Genres = src.Genres,
                Total = refreshed.Count,
                Tracks = refreshed
            };
        }

        private static List<MixTrackDto> BuildBalancedMix(
            MixTrackDto seed,
            List<MixTrackDto> rawPool,
            int limit,
            Random rng)
        {
            var result = new List<MixTrackDto> { seed };
            var usedSongKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                MakeSongKey(seed.Artist, seed.Title)
            };
            var usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(seed.Id))
            {
                usedIds.Add(seed.Id);
            }

            var seedBaseTitle = NormalizeBaseTitle(seed.Title);
            var seedArtistNorm = NormalizeSimple(seed.Artist);

            var filtered = new List<MixTrackDto>();
            foreach (var item in rawPool)
            {
                if (string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.Artist))
                {
                    continue;
                }

                var lowerTitle = item.Title.ToLowerInvariant();
                if (BlockedVersionTerms.Any(bad => lowerTitle.Contains(bad, StringComparison.Ordinal)))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(seedBaseTitle) &&
                    NormalizeBaseTitle(item.Title) == seedBaseTitle &&
                    NormalizeSimple(item.Artist) == seedArtistNorm)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(item.Id) && !usedIds.Add(item.Id))
                {
                    continue;
                }

                var key = MakeSongKey(item.Artist, item.Title);
                if (!usedSongKeys.Add(key))
                {
                    continue;
                }

                if (item.Duration is int itemDuration && itemDuration > 0 && (itemDuration < 75 || itemDuration > 720))
                {
                    continue;
                }

                filtered.Add(item);
            }

            var byArtist = filtered
                .GroupBy(t => NormalizeSimple(t.Artist))
                .Select(g => new
                {
                    ArtistKey = g.Key,
                    Items = g.OrderByDescending(x => x.LocalId > 0)
                             .ThenBy(_ => rng.Next())
                             .ToList()
                })
                .OrderBy(_ => rng.Next())
                .ToList();

            var maxPerArtistPass1 = 2;
            var maxPerSeedArtistPass1 = 4;
            var artistTaken = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                [seedArtistNorm] = 1
            };

            for (var round = 0; round < 12 && result.Count < limit; round++)
            {
                var addedInRound = false;
                var strictPass = round < 3;

                foreach (var group in byArtist)
                {
                    if (result.Count >= limit)
                    {
                        break;
                    }

                    if (round >= group.Items.Count)
                    {
                        continue;
                    }

                    var cap = strictPass
                        ? (group.ArtistKey == seedArtistNorm ? maxPerSeedArtistPass1 : maxPerArtistPass1)
                        : 10;

                    artistTaken.TryGetValue(group.ArtistKey, out var taken);
                    if (taken >= cap)
                    {
                        continue;
                    }

                    result.Add(group.Items[round]);
                    artistTaken[group.ArtistKey] = taken + 1;
                    addedInRound = true;
                }

                if (!addedInRound && strictPass)
                {
                    continue;
                }

                if (!addedInRound)
                {
                    break;
                }
            }

            return result;
        }

        private static async Task<List<MixTrackDto>> SearchItunesSongsAsync(string term, int limit)
        {
            var list = new List<MixTrackDto>();
            if (string.IsNullOrWhiteSpace(term))
            {
                return list;
            }

            var clamped = Math.Clamp(limit, 1, 50);
            var cacheKey = $"{NormalizeSimple(term)}|{clamped}";
            if (_itunesCache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAtUtc > DateTime.UtcNow)
            {
                return cached.Tracks;
            }

            try
            {
                var url = $"https://itunes.apple.com/search?media=music&entity=song&limit={clamped}&term={Uri.EscapeDataString(term)}";
                using var response = await _http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    return list;
                }

                await using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                if (!doc.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
                {
                    return list;
                }

                foreach (var item in results.EnumerateArray())
                {
                    var trackName = GetString(item, "trackName");
                    var artistName = GetString(item, "artistName");
                    if (string.IsNullOrWhiteSpace(trackName) || string.IsNullOrWhiteSpace(artistName))
                    {
                        continue;
                    }

                    var trackIdNum = item.TryGetProperty("trackId", out var tidProp) && tidProp.TryGetInt64(out var parsedId)
                        ? parsedId
                        : Math.Abs((artistName + "|" + trackName).GetHashCode());

                    var cover = GetString(item, "artworkUrl100");
                    if (!string.IsNullOrEmpty(cover))
                    {
                        cover = cover.Replace("100x100bb", "600x600bb", StringComparison.OrdinalIgnoreCase);
                    }

                    var durationMs = item.TryGetProperty("trackTimeMillis", out var msProp) && msProp.TryGetDouble(out var msVal)
                        ? msVal
                        : 0;
                    var explicitness = GetString(item, "trackExplicitness");

                    list.Add(new MixTrackDto
                    {
                        Id = $"itunes-{trackIdNum}",
                        LocalId = 0,
                        Title = trackName.Trim(),
                        Artist = artistName.Trim(),
                        ArtistId = 0,
                        Album = GetString(item, "collectionName"),
                        AlbumId = 0,
                        CoverUrl = cover,
                        AudioUrl = string.Empty,
                        PreviewUrl = GetString(item, "previewUrl"),
                        Duration = durationMs > 0 ? (int)Math.Round(durationMs / 1000.0) : 0,
                        Lyrics = string.Empty,
                        Credits = artistName.Trim(),
                        Genre = GetString(item, "primaryGenreName"),
                        IsLiked = false,
                        IsOnline = true,
                        IsExplicit = explicitness.Equals("explicit", StringComparison.OrdinalIgnoreCase)
                    });
                }

                if (list.Count > 0)
                {
                    _itunesCache[cacheKey] = new CachedItunesResult(list, DateTime.UtcNow.Add(ItunesCacheTtl));
                }
            }
            catch
            {
            }

            return list;
        }

        private static GenreCluster? ResolveCluster(List<string> detectedGenres, string artist, string title)
        {
            var combined = (string.Join(" ", detectedGenres) + " " + artist).ToLowerInvariant();
            var artistNorm = artist.Trim();

            if (!string.IsNullOrWhiteSpace(artistNorm))
            {
                foreach (var cluster in Clusters)
                {
                    if (cluster.SeedArtists.Any(a => a.Equals(artistNorm, StringComparison.OrdinalIgnoreCase)))
                    {
                        return cluster;
                    }
                }
            }

            foreach (var cluster in Clusters)
            {
                if (cluster.MatchKeywords.Any(kw => combined.Contains(kw, StringComparison.Ordinal)))
                {
                    return cluster;
                }
            }

            var titleLower = title.ToLowerInvariant();
            foreach (var cluster in Clusters)
            {
                if (cluster.Key != "pop" && cluster.MatchKeywords.Any(kw => titleLower.Contains(kw, StringComparison.Ordinal)))
                {
                    return cluster;
                }
            }

            return null;
        }

        private static string[] SplitGenreKeywords(string genre)
        {
            if (string.IsNullOrWhiteSpace(genre) || genre.Equals("Mix", StringComparison.OrdinalIgnoreCase))
            {
                return Array.Empty<string>();
            }

            return genre
                .ToLowerInvariant()
                .Split(new[] { '/', ',', '&', '-', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 3)
                .Distinct()
                .ToArray();
        }

        private static bool MatchesAnyKeyword(string? genre, IEnumerable<string> keywords)
        {
            if (string.IsNullOrWhiteSpace(genre))
            {
                return false;
            }

            var lower = genre.ToLowerInvariant();
            return keywords.Any(kw => lower.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        private static int MaxEditDistanceForLength(int length)
        {
            if (length <= 4) return 1;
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

        private static string MakeSongKey(string artist, string title)
        {
            return $"{NormalizeSimple(artist)}|{NormalizeBaseTitle(title)}";
        }

        private static string NormalizeBaseTitle(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return string.Empty;
            }

            var stripped = BracketsRegex.Replace(title, " ");
            stripped = DashSuffixRegex.Replace(stripped, string.Empty);
            stripped = FeatRegex.Replace(stripped, string.Empty);
            return NormalizeSimple(stripped);
        }

        private static string NormalizeSimple(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var cleaned = NonAlphaNumRegex.Replace(input.ToLowerInvariant(), " ");
            return MultiSpaceRegex.Replace(cleaned, " ").Trim();
        }

        private static string GetString(JsonElement el, string propName)
        {
            if (el.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString() ?? string.Empty;
            }
            return string.Empty;
        }

        private static MixTrackDto MapDbTrack(Track t, HashSet<int> likedIds, string genre)
        {
            return new MixTrackDto
            {
                Id = t.Id.ToString(),
                LocalId = t.Id,
                Title = t.Title,
                Artist = t.Artist?.Name ?? "Artist",
                ArtistId = t.ArtistId,
                Album = t.Album?.Title ?? t.Title,
                AlbumId = t.AlbumId,
                CoverUrl = t.CoverUrl ?? string.Empty,
                AudioUrl = t.AudioUrl ?? string.Empty,
                PreviewUrl = string.Empty,
                Duration = t.DurationSeconds,
                Lyrics = t.LyricsText ?? string.Empty,
                Credits = t.CreditsText ?? string.Empty,
                Genre = genre,
                IsLiked = likedIds.Contains(t.Id),
                IsOnline = false,
                IsExplicit = t.IsExplicit
            };
        }

        private static MixTrackDto CloneTrack(MixTrackDto src, string fallbackGenre)
        {
            return new MixTrackDto
            {
                Id = src.Id,
                LocalId = src.LocalId,
                Title = src.Title,
                Artist = src.Artist,
                ArtistId = src.ArtistId,
                Album = src.Album,
                AlbumId = src.AlbumId,
                CoverUrl = src.CoverUrl,
                AudioUrl = src.AudioUrl,
                PreviewUrl = src.PreviewUrl,
                Duration = src.Duration,
                Lyrics = src.Lyrics,
                Credits = src.Credits,
                Genre = string.IsNullOrWhiteSpace(src.Genre) ? fallbackGenre : src.Genre,
                IsLiked = src.IsLiked,
                IsOnline = src.IsOnline,
                IsExplicit = src.IsExplicit
            };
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

        private sealed class GenreCluster
        {
            public string Key { get; }
            public string[] DisplayGenres { get; }
            public string[] MatchKeywords { get; }
            public string[] AllowedResultKeywords { get; }
            public string[] SeedArtists { get; }

            public GenreCluster(
                string key,
                string[] displayGenres,
                string[] matchKeywords,
                string[] allowedResultKeywords,
                string[] seedArtists)
            {
                Key = key;
                DisplayGenres = displayGenres;
                MatchKeywords = matchKeywords;
                AllowedResultKeywords = allowedResultKeywords;
                SeedArtists = seedArtists;
            }
        }

        private sealed class CachedMix
        {
            public MixResponseDto Response { get; }
            public DateTime ExpiresAtUtc { get; }

            public CachedMix(MixResponseDto response, DateTime expiresAtUtc)
            {
                Response = response;
                ExpiresAtUtc = expiresAtUtc;
            }
        }

        private sealed class CachedItunesResult
        {
            public List<MixTrackDto> Tracks { get; }
            public DateTime ExpiresAtUtc { get; }

            public CachedItunesResult(List<MixTrackDto> tracks, DateTime expiresAtUtc)
            {
                Tracks = tracks;
                ExpiresAtUtc = expiresAtUtc;
            }
        }

        public sealed class MixResponseDto
        {
            public string Title { get; set; } = string.Empty;
            public string Subtitle { get; set; } = string.Empty;
            public string SeedTitle { get; set; } = string.Empty;
            public string SeedArtist { get; set; } = string.Empty;
            public string PrimaryGenre { get; set; } = string.Empty;
            public List<string> Genres { get; set; } = new();
            public int Total { get; set; }
            public List<MixTrackDto> Tracks { get; set; } = new();
        }

        public sealed class MixTrackDto
        {
            public string Id { get; set; } = string.Empty;
            public int LocalId { get; set; }
            public string Title { get; set; } = string.Empty;
            public string Artist { get; set; } = string.Empty;
            public int? ArtistId { get; set; }
            public string Album { get; set; } = string.Empty;
            public int? AlbumId { get; set; }
            public string CoverUrl { get; set; } = string.Empty;
            public string AudioUrl { get; set; } = string.Empty;
            public string PreviewUrl { get; set; } = string.Empty;
            public int? Duration { get; set; }
            public string Lyrics { get; set; } = string.Empty;
            public string Credits { get; set; } = string.Empty;
            public string Genre { get; set; } = string.Empty;
            public bool IsLiked { get; set; }
            public bool IsOnline { get; set; }
            public bool IsExplicit { get; set; }
        }
    }
}