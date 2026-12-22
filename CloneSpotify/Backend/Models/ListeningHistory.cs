namespace CloneSpotify.Models
{
    public class ListeningHistory
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public int TrackId { get; set; }
        public Track? Track { get; set; }

        public string ContextTitle { get; set; } = string.Empty;
        public string ContextType { get; set; } = "Playlist";
        public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
    }
}