namespace CloneSpotify.ViewModels
{
    public class SearchArtistCardDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public long MonthlyListeners { get; set; }
        public bool IsVerified { get; set; }
    }

    public class SearchAlbumCardDto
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

    public class SearchPlaylistCardDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public string OwnerName { get; set; } = "Spotify";
        public TrackPlayerDto? FirstTrack { get; set; }
    }

    public class BrowseCategoryDto
    {
        public int Id { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string ColorHex { get; set; } = "#282828";
        public string CoverUrl { get; set; } = string.Empty;
        public string? ParentSlug { get; set; }
        public bool IsPodcastCategory { get; set; }
    }

    public class SearchAutocompleteViewModel
    {
        public string Query { get; set; } = string.Empty;
        public TrackPlayerDto? TopTrack { get; set; }
        public SearchArtistCardDto? TopArtist { get; set; }
        public List<TrackPlayerDto> Tracks { get; set; } = new List<TrackPlayerDto>();
        public List<SearchArtistCardDto> Artists { get; set; } = new List<SearchArtistCardDto>();
        public List<SearchAlbumCardDto> Albums { get; set; } = new List<SearchAlbumCardDto>();
        public List<SearchPlaylistCardDto> Playlists { get; set; } = new List<SearchPlaylistCardDto>();
    }

    public class SearchIndexViewModel
    {
        public string Query { get; set; } = string.Empty;
        public string ActiveFilter { get; set; } = "all";
        public string TopResultType { get; set; } = "track";
        public TrackPlayerDto? TopTrack { get; set; }
        public SearchArtistCardDto? TopArtist { get; set; }
        public List<TrackPlayerDto> Tracks { get; set; } = new List<TrackPlayerDto>();
        public List<SearchArtistCardDto> Artists { get; set; } = new List<SearchArtistCardDto>();
        public List<SearchAlbumCardDto> Albums { get; set; } = new List<SearchAlbumCardDto>();
        public List<SearchPlaylistCardDto> Playlists { get; set; } = new List<SearchPlaylistCardDto>();
        public List<BrowseCategoryDto> BrowseCategories { get; set; } = new List<BrowseCategoryDto>();
        public List<UserPlaylistSummaryDto> UserPlaylists { get; set; } = new List<UserPlaylistSummaryDto>();
    }

    public class BrowseViewModel
    {
        public List<BrowseCategoryDto> Categories { get; set; } = new List<BrowseCategoryDto>();
        public List<SearchPlaylistCardDto> FeaturedPlaylists { get; set; } = new List<SearchPlaylistCardDto>();
    }

    public class CategoryDetailViewModel
    {
        public BrowseCategoryDto Category { get; set; } = new BrowseCategoryDto();
        public BrowseCategoryDto? ParentCategory { get; set; }
        public List<BrowseCategoryDto> Subcategories { get; set; } = new List<BrowseCategoryDto>();
        public List<SearchPlaylistCardDto> Playlists { get; set; } = new List<SearchPlaylistCardDto>();
        public List<TrackPlayerDto> FeaturedTracks { get; set; } = new List<TrackPlayerDto>();
    }
}