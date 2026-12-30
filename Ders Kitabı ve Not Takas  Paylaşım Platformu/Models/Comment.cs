using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.Models
{
    // İlan altındaki herkese açık soru / yorum.
    // Not: Listing ve AppUser tarafına bilerek koleksiyon eklenmedi; Listing doğrudan formdan
    // bind edildiği için dışarıdan başkası adına yorum eklenebilirdi.
    public class Comment
    {
        public const int MaxLength = 500;

        public int Id { get; set; }

        [Required]
        [StringLength(MaxLength)]
        public string Body { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Silinen yorumun altında yanıt varsa konuşma bozulmasın diye kayıt tutulur, metni gösterilmez
        public bool IsDeleted { get; set; }

        public int ListingId { get; set; }
        public Listing? Listing { get; set; }

        public string AppUserId { get; set; } = string.Empty;
        public AppUser? AppUser { get; set; }

        // Null ise ana yorum, doluysa ana yoruma verilen yanıt (tek seviye)
        public int? ParentCommentId { get; set; }
        public Comment? ParentComment { get; set; }
        public ICollection<Comment> Replies { get; set; } = new List<Comment>();
    }
}
