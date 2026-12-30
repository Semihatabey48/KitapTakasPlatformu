using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.Models
{
    public enum TradeOfferStatus
    {
        [Display(Name = "Yanıt Bekliyor")]
        Bekliyor = 0,

        // Kabul edilmiş, takas sürüyor: iki ilan da Rezerve durumundadır
        [Display(Name = "Kabul Edildi")]
        KabulEdildi = 1,

        [Display(Name = "Reddedildi")]
        Reddedildi = 2,

        [Display(Name = "Vazgeçildi")]
        Vazgecildi = 3,

        [Display(Name = "Tamamlandı")]
        Tamamlandi = 4
    }

    // Bir üyenin, başka bir ilan karşılığında kendi ilanını önermesi
    public class TradeOffer
    {
        public const int MaxMessageLength = 300;

        public int Id { get; set; }

        // İstenen ilan (sahibi teklifi alır)
        public int ListingId { get; set; }
        public Listing? Listing { get; set; }

        // Karşılığında önerilen ilan (sahibi teklifi yapar)
        public int OfferedListingId { get; set; }
        public Listing? OfferedListing { get; set; }

        [StringLength(MaxMessageLength)]
        public string? Message { get; set; }

        public TradeOfferStatus Status { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
