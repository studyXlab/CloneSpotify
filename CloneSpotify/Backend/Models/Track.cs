namespace CloneSpotify.Models
{
    public class Track
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;

        public int ArtistId { get; set; }
        public Artist? Artist { get; set; }

        public int? AlbumId { get; set; }
        public Album? Album { get; set; }

        public int DurationSeconds { get; set; }
        public string AudioUrl { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public bool IsExplicit { get; set; }
        public long PlayCount { get; set; }
        public string LyricsText { get; set; } = string.Empty;
        public string CreditsText { get; set; } = string.Empty;
        public DateTime ReleasedAt { get; set; } = DateTime.UtcNow;
    }
}