using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.ViewModels
{
    public record ConversationViewModel(AppUser Other, List<Message> Messages, bool IsBlocked);

    public record ListingCardViewModel(Listing Listing, int CommentCount, bool IsFavorite);

    public record ProfileViewModel(AppUser User, List<Listing> Listings, List<Review> Reviews, bool IsSelf);

    public record UserRatingViewModel(int Count, double Average);

    public class ReportFormViewModel
    {
        public int? ListingId { get; set; }
        public int? CommentId { get; set; }
        public string? UserId { get; set; }

        [Required(ErrorMessage = "Şikayet nedenini seçiniz.")]
        [EnumDataType(typeof(ReportReason), ErrorMessage = "Geçersiz neden.")]
        [Display(Name = "Neden")]
        public ReportReason? Reason { get; set; }

        [StringLength(Report.MaxLength, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        [Display(Name = "Açıklama (isteğe bağlı)")]
        public string? Details { get; set; }

        // Formda gösterilen "ne şikayet ediliyor" metni
        [BindNever]
        public string? TargetDescription { get; set; }
    }
}
