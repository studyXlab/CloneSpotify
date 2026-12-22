namespace CloneSpotify.Models
{
    public class BrowseCategory
    {
        public int Id { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string ColorHex { get; set; } = "#27856A";
        public string CoverUrl { get; set; } = string.Empty;
        public string? ParentSlug { get; set; }
        public bool IsPodcastCategory { get; set; }
    }
}