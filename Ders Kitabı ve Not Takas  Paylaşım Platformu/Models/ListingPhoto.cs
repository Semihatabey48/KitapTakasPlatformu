using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.Models
{
    public class ListingPhoto
    {
        public int Id { get; set; }

        public int ListingId { get; set; }

        // wwwroot/uploads/listings altındaki, sunucunun ürettiği dosya adı
        [StringLength(50)]
        public string FileName { get; set; } = string.Empty;

        public string Url => $"/uploads/listings/{FileName}";
    }
}
