using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.Models
{
    public enum ReportReason
    {
        [Display(Name = "Uygunsuz veya hakaret içeren")]
        Uygunsuz = 0,

        [Display(Name = "Dolandırıcılık şüphesi")]
        Dolandiricilik = 1,

        [Display(Name = "Spam / alakasız içerik")]
        Spam = 2,

        [Display(Name = "Telif hakkı ihlali")]
        Telif = 3,

        [Display(Name = "Taciz veya rahatsız etme")]
        Taciz = 4,

        [Display(Name = "Diğer")]
        Diger = 5
    }

    // İlan, yorum veya üye şikayeti. ListingId ve CommentId bilerek yabancı anahtar değildir:
    // içerik silinse bile şikayet ve o anki metni (TargetText) adminde kalır.
    public class Report
    {
        public const int MaxLength = 500;

        public int Id { get; set; }

        public string ReporterId { get; set; } = string.Empty;
        public AppUser? Reporter { get; set; }

        public string ReportedUserId { get; set; } = string.Empty;
        public AppUser? ReportedUser { get; set; }

        public int? ListingId { get; set; }
        public int? CommentId { get; set; }

        [StringLength(MaxLength)]
        public string TargetText { get; set; } = string.Empty;

        public ReportReason Reason { get; set; }

        [StringLength(MaxLength)]
        public string? Details { get; set; }

        public bool IsResolved { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
