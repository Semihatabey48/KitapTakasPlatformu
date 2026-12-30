namespace KitapTakasPlatformu.Models
{
    public enum NotificationType
    {
        Yorum = 0,
        TeklifGeldi = 1,
        TeklifKabulEdildi = 2,
        TeklifReddedildi = 3,
        TakastanVazgecildi = 4,
        TakasTamamlandi = 5,
        DegerlendirmeGeldi = 6
    }

    // Yorum veya takas teklifi bildirimi; türüne göre CommentId ya da TradeOfferId doludur
    public class Notification
    {
        public int Id { get; set; }

        // Bildirimi alan kullanıcı
        public string AppUserId { get; set; } = string.Empty;
        public AppUser? AppUser { get; set; }

        public NotificationType Type { get; set; }

        public int? CommentId { get; set; }
        public Comment? Comment { get; set; }

        public int? TradeOfferId { get; set; }
        public TradeOffer? TradeOffer { get; set; }

        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
