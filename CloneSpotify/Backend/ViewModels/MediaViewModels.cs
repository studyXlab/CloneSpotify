namespace CloneSpotify.ViewModels
{
    public class UserPlaylistSummaryDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }

    public class PlaylistTrackRowViewModel
    {
        public int RowNumber { get; set; }
        public TrackPlayerDto Track { get; set; } = new TrackPlayerDto();
        public string AddedDateLabel { get; set; } = string.Empty;
        public long PlayCount { get; set; }
    }

    public class PlaylistDetailViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public string AccentColorHex { get; set; } = "#282828";
        public string OwnerName { get; set; } = "Spotify";
        public bool IsLikedSongs { get; set; }
        public bool IsOwnedByCurrentUser { get; set; }
        public string TotalDurationLabel { get; set; } = "0 min";
        public List<PlaylistTrackRowViewModel> Tracks { get; set; } = new List<PlaylistTrackRowViewModel>();
        public List<TrackPlayerDto> SuggestedTracks { get; set; } = new List<TrackPlayerDto>();
        public List<UserPlaylistSummaryDto> UserPlaylists { get; set; } = new List<UserPlaylistSummaryDto>();
    }

    public class AlbumDetailViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public string AccentColorHex { get; set; } = "#282828";
        public int ReleaseYear { get; set; }
        public string AlbumType { get; set; } = "Album";
        public int ArtistId { get; set; }
        public string ArtistName { get; set; } = string.Empty;
        public string ArtistAvatarUrl { get; set; } = string.Empty;
        public string TotalDurationLabel { get; set; } = "0 min";
        public List<PlaylistTrackRowViewModel> Tracks { get; set; } = new List<PlaylistTrackRowViewModel>();
        public List<AlbumCardViewModel> MoreByArtist { get; set; } = new List<AlbumCardViewModel>();
        public List<UserPlaylistSummaryDto> UserPlaylists { get; set; } = new List<UserPlaylistSummaryDto>();
    }

    public class ArtistDetailViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = string.Empty;
        public string BannerUrl { get; set; } = string.Empty;
        public long MonthlyListeners { get; set; }
        public bool IsVerified { get; set; }
        public bool IsFollowing { get; set; }
        public List<PlaylistTrackRowViewModel> PopularTracks { get; set; } = new List<PlaylistTrackRowViewModel>();
        public List<AlbumCardViewModel> Discography { get; set; } = new List<AlbumCardViewModel>();
        public List<UserPlaylistSummaryDto> UserPlaylists { get; set; } = new List<UserPlaylistSummaryDto>();
    }
}