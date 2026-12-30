namespace KitapTakasPlatformu.Models
{
    // "İlanına yorum yapıldı" / "Yorumuna yanıt verildi" bildirimi
    public class Notification
    {
        public int Id { get; set; }

        // Bildirimi alan kullanıcı
        public string AppUserId { get; set; } = string.Empty;
        public AppUser? AppUser { get; set; }

        public int CommentId { get; set; }
        public Comment? Comment { get; set; }

        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
