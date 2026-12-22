using System.Diagnostics;

namespace CloneSpotify.Models
{
    public class Album
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;

        public int ArtistId { get; set; }
        public Artist? Artist { get; set; }

        public string CoverUrl { get; set; } = string.Empty;
        public int ReleaseYear { get; set; }
        public string AlbumType { get; set; } = "Album";
        public string AccentColorHex { get; set; } = "#1F2937";

        public ICollection<Track> Tracks { get; set; } = new List<Track>();
    }
}