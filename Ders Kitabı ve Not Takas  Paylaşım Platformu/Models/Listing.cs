using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.Models
{
    public enum ListingType
    {
        [Display(Name = "Ders Notu")]
        DersNotu = 0,

        [Display(Name = "Ders Kitabı")]
        DersKitabi = 1,

        [Display(Name = "Okuma Kitabı")]
        OkumaKitabi = 2
    }

    public class Listing
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "İlan başlığı zorunludur.")]
        [StringLength(150)]
        [Display(Name = "İlan Başlığı")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Açıklama zorunludur.")]
        [Display(Name = "Açıklama")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Materyal türü seçiniz.")]
        [Display(Name = "Materyal Türü")]
        public ListingType Type { get; set; }

        public bool IsApproved { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Opsiyonel: Kayıtlı üniversite derslerinden seçilebilir
        [Display(Name = "Kayıtlı Ders (Opsiyonel)")]
        public int? CourseId { get; set; }
        public Course? Course { get; set; }



       [StringLength(120)]
        [Display(Name = "Üniversite Adı")]
        public string? CustomUniversityName { get; set; }

        [StringLength(120)]
        [Display(Name = "Ders / Konu Adı")]
        public string? CustomCourseName { get; set; }

        public string AppUserId { get; set; } = string.Empty;
        public AppUser? AppUser { get; set; }
    }
}