using Microsoft.AspNetCore.Identity;

namespace CloneSpotify.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string DisplayName { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = string.Empty;
        public string PlanName { get; set; } = "Spotify Free";
        public string Country { get; set; } = "Ukraine";

        public bool CompactLibrary { get; set; }
        public bool ShowNowPlayingPanel { get; set; } = true;
        public bool EnableCanvas { get; set; } = true;
        public bool EnableOtherVideos { get; set; } = true;
        public bool NormalizeVolume { get; set; }
        public string StreamingQuality { get; set; } = "Automatic";
        public bool ShowListeningActivity { get; set; }
        public bool ShowFollowingOnProfile { get; set; } = true;
        public bool ShowPlaylistsOnProfile { get; set; } = true;
        public string EqualizerJson { get; set; } = "[0,0,0,0,0,0]";

        public ICollection<Playlist> Playlists { get; set; } = new List<Playlist>();
        public ICollection<UserLikedTrack> LikedTracks { get; set; } = new List<UserLikedTrack>();
        public ICollection<UserArtistFollow> FollowedArtists { get; set; } = new List<UserArtistFollow>();
        public ICollection<ListeningHistory> ListeningHistories { get; set; } = new List<ListeningHistory>();
    }
}