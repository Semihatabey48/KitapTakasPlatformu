namespace KitapTakasPlatformu.Models
{
    public class Favorite
    {
        public string AppUserId { get; set; } = string.Empty;
        public int ListingId { get; set; }
        public Listing? Listing { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
