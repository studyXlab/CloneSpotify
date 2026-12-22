using System.Diagnostics;

namespace CloneSpotify.Models
{
    public class Artist
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = string.Empty;
        public string BannerUrl { get; set; } = string.Empty;
        public long MonthlyListeners { get; set; }
        public bool IsVerified { get; set; } = true;
        public string Genre { get; set; } = string.Empty;

        public ICollection<Album> Albums { get; set; } = new List<Album>();
        public ICollection<Track> Tracks { get; set; } = new List<Track>();
        public ICollection<UserArtistFollow> Followers { get; set; } = new List<UserArtistFollow>();
    }
}