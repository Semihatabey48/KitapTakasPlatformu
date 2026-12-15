using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace KitapTakasPlatformu.Models
{
    public class Course
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ders kodu zorunludur.")]
        [StringLength(20)]
        [Display(Name = "Ders Kodu")]
        public string Code { get; set; } = string.Empty; // Örn: BLG-305

        [Required(ErrorMessage = "Ders adı zorunludur.")]
        [StringLength(150)]
        [Display(Name = "Ders Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Bölüm seçimi zorunludur.")]
        [Display(Name = "Bölüm")]
        public int DepartmentId { get; set; }
        public Department? Department { get; set; }

        public ICollection<Listing> Listings { get; set; } = new List<Listing>();
    }
}