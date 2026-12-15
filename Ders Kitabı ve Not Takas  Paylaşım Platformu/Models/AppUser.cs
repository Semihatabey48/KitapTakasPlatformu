using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace KitapTakasPlatformu.Models
{
    public class AppUser : IdentityUser
    {
        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? StudentNumber { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Property: Bir kullanıcının birden fazla ilanı olabilir
        public ICollection<Listing> Listings { get; set; } = new List<Listing>();
    }
}