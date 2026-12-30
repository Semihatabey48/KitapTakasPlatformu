using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.Models
{
    // Tamamlanan takastan sonra tarafların birbirini puanlaması
    public class Review
    {
        public const int MaxLength = 300;

        public int Id { get; set; }

        // İlan silinince teklif de silinir; puan kaybolmasın diye o zaman null olur
        public int? TradeOfferId { get; set; }
        public TradeOffer? TradeOffer { get; set; }

        public string ReviewerId { get; set; } = string.Empty;
        public AppUser? Reviewer { get; set; }

        public string ReviewedUserId { get; set; } = string.Empty;
        public AppUser? ReviewedUser { get; set; }

        public int Stars { get; set; }

        [StringLength(MaxLength)]
        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
