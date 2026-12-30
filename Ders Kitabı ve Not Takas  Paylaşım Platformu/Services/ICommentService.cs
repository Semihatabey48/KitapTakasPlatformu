using KitapTakasPlatformu.Models;

namespace KitapTakasPlatformu.Services
{
    public interface ICommentService
    {
        Task<List<Comment>> GetForListingAsync(int listingId);
        Task<Dictionary<int, int>> GetCountsAsync(IEnumerable<int> listingIds);

        // Hata varsa kullanıcıya gösterilecek mesajı, yoksa eklenen yorumun Id'sini döndürür
        Task<(int? CommentId, string? Error)> AddAsync(int listingId, string userId, string? body, int? replyToId);

        // Silinen yorumun ilan Id'si; yorum yoksa veya yetki yoksa null
        Task<int?> DeleteAsync(int commentId, string userId, bool isAdmin);

        // Kullanıcı hesabı silinmeden önce yorum ve bildirimlerini temizler
        Task DeleteAllForUserAsync(string userId);

        Task<int> GetUnreadCountAsync(string userId);
        Task<List<Notification>> GetNotificationsAsync(string userId, int take);
        Task<Notification?> MarkReadAsync(int notificationId, string userId);
        Task MarkAllReadAsync(string userId);
    }
}
