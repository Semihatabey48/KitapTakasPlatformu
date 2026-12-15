using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.Models
{
    public class Department
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Bölüm adı zorunludur.")]
        [StringLength(150, ErrorMessage = "Bölüm adı en fazla 150 karakter olabilir.")]
        [Display(Name = "Bölüm Adı")]
        public string Name { get; set; } = string.Empty;

        // Navigation Property: Bir bölümde birden fazla ders olabilir
        public ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}