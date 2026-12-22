namespace CloneSpotify.ViewModels
{
    public class TrackPlayerDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Artist { get; set; } = string.Empty;
        public int ArtistId { get; set; }
        public string Album { get; set; } = string.Empty;
        public int? AlbumId { get; set; }
        public string CoverUrl { get; set; } = string.Empty;
        public string AudioUrl { get; set; } = string.Empty;
        public int Duration { get; set; }
        public string Lyrics { get; set; } = string.Empty;
        public string Credits { get; set; } = string.Empty;
        public bool IsLiked { get; set; }
        public bool IsExplicit { get; set; }
    }

    public class QuickAccessItemViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public string LinkUrl { get; set; } = string.Empty;
        public bool IsLikedSongs { get; set; }
        public TrackPlayerDto? FirstTrack { get; set; }
    }

    public class ArtistCardViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = string.Empty;
        public TrackPlayerDto? TopTrack { get; set; }
    }

    public class AlbumCardViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string ArtistName { get; set; } = string.Empty;
        public int ArtistId { get; set; }
        public string CoverUrl { get; set; } = string.Empty;
        public int ReleaseYear { get; set; }
        public string AlbumType { get; set; } = "Album";
        public TrackPlayerDto? FirstTrack { get; set; }
    }

    public class PlaylistCardViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public TrackPlayerDto? FirstTrack { get; set; }
    }

    public class HomeIndexViewModel
    {
        public bool IsAuthenticated { get; set; }
        public string ActiveFilter { get; set; } = "all";
        public string SeedArtistName { get; set; } = string.Empty;
        public string SeedArtistAvatarUrl { get; set; } = string.Empty;
        public int SeedArtistId { get; set; }

        public List<QuickAccessItemViewModel> QuickAccessItems { get; set; } = new List<QuickAccessItemViewModel>();
        public List<TrackPlayerDto> TrendingTracks { get; set; } = new List<TrackPlayerDto>();
        public List<ArtistCardViewModel> PopularArtists { get; set; } = new List<ArtistCardViewModel>();
        public List<AlbumCardViewModel> PopularAlbums { get; set; } = new List<AlbumCardViewModel>();
        public List<PlaylistCardViewModel> PopularRadio { get; set; } = new List<PlaylistCardViewModel>();
        public List<PlaylistCardViewModel> PodcastPlaylists { get; set; } = new List<PlaylistCardViewModel>();
        public List<AlbumCardViewModel> MoreLikeAlbums { get; set; } = new List<AlbumCardViewModel>();
    }
}