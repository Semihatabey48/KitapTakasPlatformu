using System.ComponentModel.DataAnnotations;

namespace KitapTakasPlatformu.Models
{
    // İki üye arasındaki özel mesaj. Konuşma ayrı tutulmaz; iki kişi arasındaki mesajlardan oluşur.
    public class Message
    {
        public const int MaxLength = 1000;

        public int Id { get; set; }

        public string SenderId { get; set; } = string.Empty;
        public AppUser? Sender { get; set; }

        public string RecipientId { get; set; } = string.Empty;
        public AppUser? Recipient { get; set; }

        [StringLength(MaxLength)]
        public string Body { get; set; } = string.Empty;

        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    // Engelleme iki yönde de mesajı durdurur
    public class UserBlock
    {
        public string BlockerId { get; set; } = string.Empty;
        public string BlockedId { get; set; } = string.Empty;
    }
}
