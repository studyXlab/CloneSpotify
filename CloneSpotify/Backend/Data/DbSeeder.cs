using CloneSpotify.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await context.Database.MigrateAsync();

            var adminUser = await userManager.FindByNameAsync("admin");
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = "admin",
                    Email = "admin@spotify.com",
                    EmailConfirmed = true,
                    DisplayName = "admin",
                    AvatarUrl = "",
                    PlanName = "Spotify Free",
                    Country = "Ukraine",
                    CompactLibrary = false,
                    ShowNowPlayingPanel = true,
                    EnableCanvas = true,
                    EnableOtherVideos = true,
                    NormalizeVolume = false,
                    StreamingQuality = "Automatic",
                    ShowListeningActivity = false,
                    ShowFollowingOnProfile = true,
                    ShowPlaylistsOnProfile = true,
                    EqualizerJson = "[0,0,0,0,0,0]"
                };

                await userManager.CreateAsync(adminUser, "Admin123!");
            }

            if (!await context.Artists.AnyAsync())
            {
                var slipknot = new Artist
                {
                    Name = "Slipknot",
                    Bio = "Grammy-winning heavy metal collective from Des Moines, Iowa known for intense live performances and masked imagery.",
                    AvatarUrl = "https://picsum.photos/seed/slipknot-artist/400/400",
                    BannerUrl = "https://picsum.photos/seed/slipknot-banner/1200/400",
                    MonthlyListeners = 14820450,
                    IsVerified = true,
                    Genre = "Metal"
                };

                var bmth = new Artist
                {
                    Name = "Bring Me The Horizon",
                    Bio = "British rock band from Sheffield blending metalcore, electronic rock, and stadium anthems.",
                    AvatarUrl = "https://picsum.photos/seed/bmth-artist/400/400",
                    BannerUrl = "https://picsum.photos/seed/bmth-banner/1200/400",
                    MonthlyListeners = 13940120,
                    IsVerified = true,
                    Genre = "Rock"
                };

                var linkinPark = new Artist
                {
                    Name = "Linkin Park",
                    Bio = "Iconic American rock band fusing alternative rock, hip-hop, and electronic textures.",
                    AvatarUrl = "https://picsum.photos/seed/linkinpark-artist/400/400",
                    BannerUrl = "https://picsum.photos/seed/linkinpark-banner/1200/400",
                    MonthlyListeners = 48510300,
                    IsVerified = true,
                    Genre = "Rock"
                };

                var theWeeknd = new Artist
                {
                    Name = "The Weeknd",
                    Bio = "Canadian singer, songwriter, and record producer pioneering dark synth-pop and alternative R&B.",
                    AvatarUrl = "https://picsum.photos/seed/weeknd-artist/400/400",
                    BannerUrl = "https://picsum.photos/seed/weeknd-banner/1200/400",
                    MonthlyListeners = 112450890,
                    IsVerified = true,
                    Genre = "Pop"
                };

                var daftPunk = new Artist
                {
                    Name = "Daft Punk",
                    Bio = "Legendary French electronic music duo shaping modern house, synth-pop, and dance culture.",
                    AvatarUrl = "https://picsum.photos/seed/daftpunk-artist/400/400",
                    BannerUrl = "https://picsum.photos/seed/daftpunk-banner/1200/400",
                    MonthlyListeners = 24600110,
                    IsVerified = true,
                    Genre = "Dance/Electronic"
                };

                var metallica = new Artist
                {
                    Name = "Metallica",
                    Bio = "One of the most influential heavy metal bands in music history, formed in Los Angeles in 1981.",
                    AvatarUrl = "https://picsum.photos/seed/metallica-artist/400/400",
                    BannerUrl = "https://picsum.photos/seed/metallica-banner/1200/400",
                    MonthlyListeners = 27890400,
                    IsVerified = true,
                    Genre = "Metal"
                };

                var ladyGaga = new Artist
                {
                    Name = "Lady Gaga",
                    Bio = "Academy Award and Grammy-winning singer, songwriter, and performer.",
                    AvatarUrl = "https://picsum.photos/seed/ladygaga-artist/400/400",
                    BannerUrl = "https://picsum.photos/seed/ladygaga-banner/1200/400",
                    MonthlyListeners = 86210000,
                    IsVerified = true,
                    Genre = "Pop"
                };

                var arcticMonkeys = new Artist
                {
                    Name = "Arctic Monkeys",
                    Bio = "English indie rock band formed in Sheffield, celebrated for razor-sharp lyricism and riffs.",
                    AvatarUrl = "https://picsum.photos/seed/arcticmonkeys-artist/400/400",
                    BannerUrl = "https://picsum.photos/seed/arcticmonkeys-banner/1200/400",
                    MonthlyListeners = 51320700,
                    IsVerified = true,
                    Genre = "Indie"
                };

                context.Artists.AddRange(slipknot, bmth, linkinPark, theWeeknd, daftPunk, metallica, ladyGaga, arcticMonkeys);
                await context.SaveChangesAsync();

                var vol3Album = new Album
                {
                    Title = "Vol. 3: (The Subliminal Verses)",
                    ArtistId = slipknot.Id,
                    CoverUrl = "https://picsum.photos/seed/vol3-cover/400/400",
                    ReleaseYear = 2004,
                    AlbumType = "Album",
                    AccentColorHex = "#7F1D1D"
                };

                var allHopeAlbum = new Album
                {
                    Title = "All Hope Is Gone",
                    ArtistId = slipknot.Id,
                    CoverUrl = "https://picsum.photos/seed/allhope-cover/400/400",
                    ReleaseYear = 2008,
                    AlbumType = "Album",
                    AccentColorHex = "#374151"
                };

                var nexGenAlbum = new Album
                {
                    Title = "POST HUMAN: NeX GEn",
                    ArtistId = bmth.Id,
                    CoverUrl = "https://picsum.photos/seed/nexgen-cover/400/400",
                    ReleaseYear = 2024,
                    AlbumType = "Album",
                    AccentColorHex = "#1E3A8A"
                };

                var meteoraAlbum = new Album
                {
                    Title = "Meteora",
                    ArtistId = linkinPark.Id,
                    CoverUrl = "https://picsum.photos/seed/meteora-cover/400/400",
                    ReleaseYear = 2003,
                    AlbumType = "Album",
                    AccentColorHex = "#4B5563"
                };

                var afterHoursAlbum = new Album
                {
                    Title = "After Hours",
                    ArtistId = theWeeknd.Id,
                    CoverUrl = "https://picsum.photos/seed/afterhours-cover/400/400",
                    ReleaseYear = 2020,
                    AlbumType = "Album",
                    AccentColorHex = "#991B1B"
                };

                var ramAlbum = new Album
                {
                    Title = "Random Access Memories",
                    ArtistId = daftPunk.Id,
                    CoverUrl = "https://picsum.photos/seed/ram-cover/400/400",
                    ReleaseYear = 2013,
                    AlbumType = "Album",
                    AccentColorHex = "#1F2937"
                };

                var masterAlbum = new Album
                {
                    Title = "Master of Puppets",
                    ArtistId = metallica.Id,
                    CoverUrl = "https://picsum.photos/seed/master-cover/400/400",
                    ReleaseYear = 1986,
                    AlbumType = "Album",
                    AccentColorHex = "#7C2D12"
                };

                var amAlbum = new Album
                {
                    Title = "AM",
                    ArtistId = arcticMonkeys.Id,
                    CoverUrl = "https://picsum.photos/seed/am-cover/400/400",
                    ReleaseYear = 2013,
                    AlbumType = "Album",
                    AccentColorHex = "#111827"
                };

                context.Albums.AddRange(vol3Album, allHopeAlbum, nexGenAlbum, meteoraAlbum, afterHoursAlbum, ramAlbum, masterAlbum, amAlbum);
                await context.SaveChangesAsync();

                var t1 = new Track
                {
                    Title = "Duality",
                    ArtistId = slipknot.Id,
                    AlbumId = vol3Album.Id,
                    DurationSeconds = 252,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-1.mp3",
                    CoverUrl = vol3Album.CoverUrl,
                    IsExplicit = false,
                    PlayCount = 684120500,
                    LyricsText = "I push my fingers into my eyes\nIt's the only thing that slowly stops the ache\nBut it's made of all the things I have to take\nJesus, it never ends, it works its way inside\nIf the pain goes on, I'm not gonna make it",
                    CreditsText = "Performed by Slipknot • Written by Corey Taylor, Paul Gray, Joey Jordison • Produced by Rick Rubin",
                    ReleasedAt = DateTime.UtcNow.AddDays(-2)
                };

                var t2 = new Track
                {
                    Title = "Psychosocial",
                    ArtistId = slipknot.Id,
                    AlbumId = allHopeAlbum.Id,
                    DurationSeconds = 284,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-2.mp3",
                    CoverUrl = allHopeAlbum.CoverUrl,
                    IsExplicit = false,
                    PlayCount = 621400300,
                    LyricsText = "I did my time and I want out\nSo effusive, fade, it doesn't cut\nThe soul is not so vibrant\nThe reckoning, the sickening\nPackaging subversion, pseudo-sacrosanct perversion",
                    CreditsText = "Performed by Slipknot • Produced by Dave Fortman",
                    ReleasedAt = DateTime.UtcNow.AddDays(-5)
                };

                var t3 = new Track
                {
                    Title = "Snuff",
                    ArtistId = slipknot.Id,
                    AlbumId = allHopeAlbum.Id,
                    DurationSeconds = 276,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-3.mp3",
                    CoverUrl = allHopeAlbum.CoverUrl,
                    IsExplicit = false,
                    PlayCount = 412800900,
                    LyricsText = "Bury all your secrets in my skin\nCome away with innocence and leave me with my sins\nThe air around me still feels like a cage\nAnd love is just a camouflage for what resembles rage again",
                    CreditsText = "Performed by Slipknot • Written by Corey Taylor",
                    ReleasedAt = DateTime.UtcNow.AddDays(-10)
                };

                var t4 = new Track
                {
                    Title = "Kool-Aid",
                    ArtistId = bmth.Id,
                    AlbumId = nexGenAlbum.Id,
                    DurationSeconds = 228,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-4.mp3",
                    CoverUrl = nexGenAlbum.CoverUrl,
                    IsExplicit = true,
                    PlayCount = 145920000,
                    LyricsText = "We are the children of the devolution\nThe rotten fruit of a damaged tree\nNobody loves you like I love you\nDrink the Kool-Aid, set yourself free",
                    CreditsText = "Performed by Bring Me The Horizon • Produced by Oliver Sykes, Jordan Fish",
                    ReleasedAt = DateTime.UtcNow.AddDays(-1)
                };

                var t5 = new Track
                {
                    Title = "Numb",
                    ArtistId = linkinPark.Id,
                    AlbumId = meteoraAlbum.Id,
                    DurationSeconds = 187,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-5.mp3",
                    CoverUrl = meteoraAlbum.CoverUrl,
                    IsExplicit = false,
                    PlayCount = 1980450200,
                    LyricsText = "I'm tired of being what you want me to be\nFeeling so faithless, lost under the surface\nDon't know what you're expecting of me\nPut under the pressure of walking in your shoes",
                    CreditsText = "Performed by Linkin Park • Produced by Don Gilmore",
                    ReleasedAt = DateTime.UtcNow.AddDays(-20)
                };

                var t6 = new Track
                {
                    Title = "Blinding Lights",
                    ArtistId = theWeeknd.Id,
                    AlbumId = afterHoursAlbum.Id,
                    DurationSeconds = 200,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-6.mp3",
                    CoverUrl = afterHoursAlbum.CoverUrl,
                    IsExplicit = false,
                    PlayCount = 4520100900,
                    LyricsText = "I've been tryna call\nI've been on my own for long enough\nMaybe you can show me how to love, maybe\nI'm going through withdrawals",
                    CreditsText = "Performed by The Weeknd • Produced by Max Martin, Oscar Holter, The Weeknd",
                    ReleasedAt = DateTime.UtcNow.AddDays(-15)
                };

                var t7 = new Track
                {
                    Title = "Get Lucky",
                    ArtistId = daftPunk.Id,
                    AlbumId = ramAlbum.Id,
                    DurationSeconds = 248,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-7.mp3",
                    CoverUrl = ramAlbum.CoverUrl,
                    IsExplicit = false,
                    PlayCount = 1120540000,
                    LyricsText = "Like the legend of the phoenix\nAll ends with beginnings\nWhat keeps the planet spinning\nThe force from the beginning",
                    CreditsText = "Performed by Daft Punk feat. Pharrell Williams and Nile Rodgers",
                    ReleasedAt = DateTime.UtcNow.AddDays(-30)
                };

                var t8 = new Track
                {
                    Title = "Master of Puppets",
                    ArtistId = metallica.Id,
                    AlbumId = masterAlbum.Id,
                    DurationSeconds = 515,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-8.mp3",
                    CoverUrl = masterAlbum.CoverUrl,
                    IsExplicit = false,
                    PlayCount = 945320100,
                    LyricsText = "End of passion play, crumbling away\nI'm your source of self-destruction\nVeins that pump with fear, sucking darkest clear\nLeading on your death's construction",
                    CreditsText = "Performed by Metallica • Produced by Flemming Rasmussen",
                    ReleasedAt = DateTime.UtcNow.AddDays(-40)
                };

                var t9 = new Track
                {
                    Title = "Do I Wanna Know?",
                    ArtistId = arcticMonkeys.Id,
                    AlbumId = amAlbum.Id,
                    DurationSeconds = 272,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-9.mp3",
                    CoverUrl = amAlbum.CoverUrl,
                    IsExplicit = false,
                    PlayCount = 2310400800,
                    LyricsText = "Have you got colour in your cheeks?\nDo you ever get that fear that you can't shift\nThe type that sticks around like summat in your teeth?",
                    CreditsText = "Performed by Arctic Monkeys • Produced by James Ford",
                    ReleasedAt = DateTime.UtcNow.AddDays(-12)
                };

                var t10 = new Track
                {
                    Title = "Abracadabra",
                    ArtistId = ladyGaga.Id,
                    AlbumId = null,
                    DurationSeconds = 223,
                    AudioUrl = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-10.mp3",
                    CoverUrl = "https://picsum.photos/seed/abracadabra-cover/400/400",
                    IsExplicit = false,
                    PlayCount = 310450000,
                    LyricsText = "Pay the toll to the angels\nDrawin' circles in the clouds\nKeep your mind on the distance\nWhen the devil turns around",
                    CreditsText = "Performed by Lady Gaga • Produced by Lady Gaga, Andrew Watt, Cirkut",
                    ReleasedAt = DateTime.UtcNow.AddHours(-18)
                };

                context.Tracks.AddRange(t1, t2, t3, t4, t5, t6, t7, t8, t9, t10);
                await context.SaveChangesAsync();

                var p1 = new Playlist
                {
                    Title = "Discover Weekly",
                    Description = "Your weekly mixtape of fresh music. Enjoy new music and deep cuts picked for you.",
                    CoverUrl = "https://picsum.photos/seed/discover-weekly/400/400",
                    AccentColorHex = "#1E3A8A",
                    IsEditorial = true,
                    CategorySlug = "made-for-you"
                };

                var p2 = new Playlist
                {
                    Title = "Rock Classics",
                    Description = "Rock legends & epic songs that continue to inspire generations.",
                    CoverUrl = "https://picsum.photos/seed/rock-classics/400/400",
                    AccentColorHex = "#7F1D1D",
                    IsEditorial = true,
                    CategorySlug = "rock"
                };

                var p3 = new Playlist
                {
                    Title = "Slipknot Radio",
                    Description = "With Bring Me The Horizon, Linkin Park, Metallica and more.",
                    CoverUrl = "https://picsum.photos/seed/slipknot-radio/400/400",
                    AccentColorHex = "#4C1D95",
                    IsEditorial = true,
                    CategorySlug = "music"
                };

                var p4 = new Playlist
                {
                    Title = "Today's Top Hits",
                    Description = "The hottest tracks in the world right now.",
                    CoverUrl = "https://picsum.photos/seed/top-hits/400/400",
                    AccentColorHex = "#065F46",
                    IsEditorial = true,
                    CategorySlug = "pop"
                };

                var p5 = new Playlist
                {
                    Title = "Late Night Electronic",
                    Description = "Driving synths and midnight beats for deep focus.",
                    CoverUrl = "https://picsum.photos/seed/electronic-mix/400/400",
                    AccentColorHex = "#312E81",
                    IsEditorial = true,
                    CategorySlug = "dance-electronic"
                };

                var p6 = new Playlist
                {
                    Title = "The Daily Laughs Comedy",
                    Description = "Top stand-up clips and hilarious conversations from leading comedians.",
                    CoverUrl = "https://picsum.photos/seed/comedy-podcast/400/400",
                    AccentColorHex = "#9D174D",
                    IsEditorial = true,
                    CategorySlug = "comedy"
                };

                context.Playlists.AddRange(p1, p2, p3, p4, p5, p6);
                await context.SaveChangesAsync();

                context.PlaylistTracks.AddRange(
                    new PlaylistTrack { PlaylistId = p1.Id, TrackId = t1.Id, OrderIndex = 1 },
                    new PlaylistTrack { PlaylistId = p1.Id, TrackId = t4.Id, OrderIndex = 2 },
                    new PlaylistTrack { PlaylistId = p1.Id, TrackId = t6.Id, OrderIndex = 3 },
                    new PlaylistTrack { PlaylistId = p1.Id, TrackId = t9.Id, OrderIndex = 4 },
                    new PlaylistTrack { PlaylistId = p2.Id, TrackId = t5.Id, OrderIndex = 1 },
                    new PlaylistTrack { PlaylistId = p2.Id, TrackId = t8.Id, OrderIndex = 2 },
                    new PlaylistTrack { PlaylistId = p2.Id, TrackId = t1.Id, OrderIndex = 3 },
                    new PlaylistTrack { PlaylistId = p2.Id, TrackId = t9.Id, OrderIndex = 4 },
                    new PlaylistTrack { PlaylistId = p3.Id, TrackId = t1.Id, OrderIndex = 1 },
                    new PlaylistTrack { PlaylistId = p3.Id, TrackId = t2.Id, OrderIndex = 2 },
                    new PlaylistTrack { PlaylistId = p3.Id, TrackId = t3.Id, OrderIndex = 3 },
                    new PlaylistTrack { PlaylistId = p3.Id, TrackId = t4.Id, OrderIndex = 4 },
                    new PlaylistTrack { PlaylistId = p3.Id, TrackId = t5.Id, OrderIndex = 5 },
                    new PlaylistTrack { PlaylistId = p4.Id, TrackId = t6.Id, OrderIndex = 1 },
                    new PlaylistTrack { PlaylistId = p4.Id, TrackId = t10.Id, OrderIndex = 2 },
                    new PlaylistTrack { PlaylistId = p4.Id, TrackId = t7.Id, OrderIndex = 3 },
                    new PlaylistTrack { PlaylistId = p5.Id, TrackId = t7.Id, OrderIndex = 1 },
                    new PlaylistTrack { PlaylistId = p5.Id, TrackId = t6.Id, OrderIndex = 2 },
                    new PlaylistTrack { PlaylistId = p6.Id, TrackId = t9.Id, OrderIndex = 1 },
                    new PlaylistTrack { PlaylistId = p6.Id, TrackId = t7.Id, OrderIndex = 2 }
                );

                context.UserLikedTracks.AddRange(
                    new UserLikedTrack { UserId = adminUser.Id, TrackId = t1.Id, LikedAt = DateTime.UtcNow.AddHours(-4) },
                    new UserLikedTrack { UserId = adminUser.Id, TrackId = t5.Id, LikedAt = DateTime.UtcNow.AddHours(-3) },
                    new UserLikedTrack { UserId = adminUser.Id, TrackId = t6.Id, LikedAt = DateTime.UtcNow.AddHours(-1) }
                );

                context.UserArtistFollows.Add(
                    new UserArtistFollow { UserId = adminUser.Id, ArtistId = slipknot.Id, FollowedAt = DateTime.UtcNow.AddHours(-2) }
                );

                context.ListeningHistories.AddRange(
                    new ListeningHistory { UserId = adminUser.Id, TrackId = t1.Id, ContextTitle = "Liked Songs", ContextType = "Liked Songs", PlayedAt = DateTime.UtcNow.AddMinutes(-20) },
                    new ListeningHistory { UserId = adminUser.Id, TrackId = t2.Id, ContextTitle = "All Hope Is Gone", ContextType = "Album", PlayedAt = DateTime.UtcNow.AddHours(-2) },
                    new ListeningHistory { UserId = adminUser.Id, TrackId = t5.Id, ContextTitle = "Slipknot Radio", ContextType = "Playlist", PlayedAt = DateTime.UtcNow.AddHours(-5) }
                );

                await context.SaveChangesAsync();
            }

            if (!await context.BrowseCategories.AnyAsync())
            {
                context.BrowseCategories.AddRange(
                    new BrowseCategory { Slug = "music", Title = "Music", ColorHex = "#DC148C", CoverUrl = "https://picsum.photos/seed/cat-music/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "podcasts", Title = "Podcasts", ColorHex = "#006450", CoverUrl = "https://picsum.photos/seed/cat-podcasts/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "audiobooks", Title = "Audiobooks", ColorHex = "#1E3264", CoverUrl = "https://picsum.photos/seed/cat-audiobooks/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "live-events", Title = "Live Events", ColorHex = "#8400E7", CoverUrl = "https://picsum.photos/seed/cat-live/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "made-for-you", Title = "Made For You", ColorHex = "#1E3264", CoverUrl = "https://picsum.photos/seed/cat-made/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "2026-in-music", Title = "2026 in Music", ColorHex = "#503750", CoverUrl = "https://picsum.photos/seed/cat-2026m/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "2026-in-podcasts", Title = "2026 in Podcasts", ColorHex = "#27856A", CoverUrl = "https://picsum.photos/seed/cat-2026p/200/200", ParentSlug = "podcasts", IsPodcastCategory = true },
                    new BrowseCategory { Slug = "new-releases", Title = "New Releases", ColorHex = "#608108", CoverUrl = "https://picsum.photos/seed/cat-new/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "pop", Title = "Pop", ColorHex = "#477D95", CoverUrl = "https://picsum.photos/seed/cat-pop/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "hip-hop", Title = "Hip-Hop", ColorHex = "#BC5900", CoverUrl = "https://picsum.photos/seed/cat-hiphop/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "rock", Title = "Rock", ColorHex = "#E91429", CoverUrl = "https://picsum.photos/seed/cat-rock/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "mood", Title = "Mood", ColorHex = "#E1118C", CoverUrl = "https://picsum.photos/seed/cat-mood/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "charts", Title = "Charts", ColorHex = "#8D67AB", CoverUrl = "https://picsum.photos/seed/cat-charts/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "comedy", Title = "Comedy", ColorHex = "#AF2896", CoverUrl = "https://picsum.photos/seed/cat-comedy/200/200", ParentSlug = "podcasts", IsPodcastCategory = true },
                    new BrowseCategory { Slug = "educational", Title = "Educational", ColorHex = "#477D95", CoverUrl = "https://picsum.photos/seed/cat-edu/200/200", ParentSlug = "podcasts", IsPodcastCategory = true },
                    new BrowseCategory { Slug = "true-crime", Title = "True Crime", ColorHex = "#1E3264", CoverUrl = "https://picsum.photos/seed/cat-crime/200/200", ParentSlug = "podcasts", IsPodcastCategory = true },
                    new BrowseCategory { Slug = "sports", Title = "Sports", ColorHex = "#DC148C", CoverUrl = "https://picsum.photos/seed/cat-sports/200/200", ParentSlug = "podcasts", IsPodcastCategory = true },
                    new BrowseCategory { Slug = "dance-electronic", Title = "Dance/Electronic", ColorHex = "#D84000", CoverUrl = "https://picsum.photos/seed/cat-dance/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "chill", Title = "Chill", ColorHex = "#D84000", CoverUrl = "https://picsum.photos/seed/cat-chill/200/200", IsPodcastCategory = false },
                    new BrowseCategory { Slug = "indie", Title = "Indie", ColorHex = "#E91429", CoverUrl = "https://picsum.photos/seed/cat-indie/200/200", IsPodcastCategory = false }
                );

                await context.SaveChangesAsync();
            }
        }
    }
}