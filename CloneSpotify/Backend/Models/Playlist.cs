namespace CloneSpotify.Models
{
    public class Playlist
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;

        public string? OwnerId { get; set; }
        public ApplicationUser? Owner { get; set; }

        public string AccentColorHex { get; set; } = "#2E77D0";
        public bool IsEditorial { get; set; }
        public string? CategorySlug { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<PlaylistTrack> PlaylistTracks { get; set; } = new List<PlaylistTrack>();
    }
}