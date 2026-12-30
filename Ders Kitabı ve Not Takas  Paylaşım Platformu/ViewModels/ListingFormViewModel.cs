using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.ViewModels
{
    // İlan formu Listing'e doğrudan bind edilmez: kullanıcı yalnızca buradaki alanları gönderebilir
    public class ListingFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "İlan başlığı zorunludur.")]
        [StringLength(150, ErrorMessage = "Başlık en fazla 150 karakter olabilir.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Açıklama zorunludur.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Materyal türü seçiniz.")]
        [EnumDataType(typeof(ListingType), ErrorMessage = "Geçersiz materyal türü.")]
        public ListingType? Type { get; set; }

        public int? CourseId { get; set; }

        [StringLength(120, ErrorMessage = "Ders / konu adı en fazla 120 karakter olabilir.")]
        public string? CustomCourseName { get; set; }

        public List<IFormFile> Photos { get; set; } = new();

        // Düzenlemede kaldırılacak mevcut fotoğraflar
        public List<int> RemovePhotoIds { get; set; } = new();

        [BindNever]
        public List<ListingPhoto> ExistingPhotos { get; set; } = new();
    }
}
