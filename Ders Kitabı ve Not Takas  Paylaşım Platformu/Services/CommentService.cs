using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Services
{
    public class CommentService : ICommentService
    {
        // Spam önlemi: bir kullanıcı dakikada en fazla bu kadar yorum yazabilir
        private const int MaxCommentsPerMinute = 5;

        private readonly ApplicationDbContext _context;

        public CommentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Comment>> GetForListingAsync(int listingId)
        {
            var all = await _context.Comments
                .AsNoTrackingWithIdentityResolution()
                .Include(c => c.AppUser)
                .Where(c => c.ListingId == listingId)
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .ToListAsync();

            var replies = all.Where(c => c.ParentCommentId != null && !c.IsDeleted)
                .ToLookup(c => c.ParentCommentId!.Value);

            var roots = all.Where(c => c.ParentCommentId == null).Reverse().ToList();
            foreach (var root in roots)
                root.Replies = replies[root.Id].ToList();

            // Silinmiş ana yorum yalnızca altında yanıt varsa yer tutucu olarak kalır
            return roots.Where(c => !c.IsDeleted || c.Replies.Count > 0).ToList();
        }

        public async Task<Dictionary<int, int>> GetCountsAsync(IEnumerable<int> listingIds)
        {
            var ids = listingIds.ToList();
            return await _context.Comments
                .Where(c => ids.Contains(c.ListingId) && !c.IsDeleted)
                .GroupBy(c => c.ListingId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);
        }

        public async Task<(int? CommentId, string? Error)> AddAsync(int listingId, string userId, string? body, int? replyToId)
        {
            // Tarayıcı satır sonlarını \r\n gönderir; uzunluk sınırı tarayıcıyla aynı sayılsın
            body = (body ?? string.Empty).Replace("\r\n", "\n").Trim();
            if (body.Length == 0)
                return (null, "Yorum boş olamaz.");
            if (body.Length > Comment.MaxLength)
                return (null, $"Yorum en fazla {Comment.MaxLength} karakter olabilir.");

            var listing = await _context.Listings
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == listingId && l.IsApproved);
            if (listing == null)
                return (null, "İlan bulunamadı veya yayında değil.");

            Comment? replyTo = null;
            if (replyToId != null)
            {
                replyTo = await _context.Comments
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == replyToId && c.ListingId == listingId && !c.IsDeleted);
                if (replyTo == null)
                    return (null, "Yanıtlamak istediğiniz yorum artık mevcut değil.");
            }

            var since = DateTime.Now.AddMinutes(-1);
            if (await _context.Comments.CountAsync(c => c.AppUserId == userId && c.CreatedAt > since) >= MaxCommentsPerMinute)
                return (null, "Çok hızlı yorum yapıyorsunuz. Lütfen biraz bekleyip tekrar deneyin.");

            var comment = new Comment
            {
                Body = body,
                ListingId = listingId,
                AppUserId = userId,
                ParentCommentId = replyTo == null ? null : replyTo.ParentCommentId ?? replyTo.Id
            };
            _context.Comments.Add(comment);

            // İlan sahibine ve yanıtlanan kişiye haber ver (kendisi hariç, aynı kişiye tek bildirim)
            var recipients = new HashSet<string> { listing.AppUserId };
            if (replyTo != null) recipients.Add(replyTo.AppUserId);
            recipients.Remove(userId);

            foreach (var recipient in recipients)
                _context.Notifications.Add(new Notification { AppUserId = recipient, Comment = comment });

            await _context.SaveChangesAsync();
            return (comment.Id, null);
        }

        public async Task<int?> DeleteAsync(int commentId, string userId, bool isAdmin)
        {
            var comment = await _context.Comments.FirstOrDefaultAsync(c => c.Id == commentId && !c.IsDeleted);
            if (comment == null || (comment.AppUserId != userId && !isAdmin))
                return null;

            comment.IsDeleted = true;
            await _context.SaveChangesAsync();
            return comment.ListingId;
        }

        public async Task DeleteAllForUserAsync(string userId)
        {
            await _context.Notifications.Where(n => n.AppUserId == userId).ExecuteDeleteAsync();

            // Kullanıcının yorumları ve o yorumlara verilen yanıtlar; bildirimleri DB cascade siler
            await _context.Comments
                .Where(c => c.AppUserId == userId
                    || (c.ParentComment != null && c.ParentComment.AppUserId == userId))
                .ExecuteDeleteAsync();
        }

        public Task<int> GetUnreadCountAsync(string userId) =>
            VisibleNotifications(userId).CountAsync(n => !n.IsRead);

        public Task<List<Notification>> GetNotificationsAsync(string userId, int take) =>
            VisibleNotifications(userId)
                .AsNoTracking()
                .Include(n => n.Comment!).ThenInclude(c => c.AppUser)
                .Include(n => n.Comment!).ThenInclude(c => c.Listing)
                .Include(n => n.TradeOffer!).ThenInclude(o => o.Listing!).ThenInclude(l => l.AppUser)
                .Include(n => n.TradeOffer!).ThenInclude(o => o.OfferedListing!).ThenInclude(l => l.AppUser)
                .OrderByDescending(n => n.Id)
                .Take(take)
                .ToListAsync();

        public async Task<Notification?> MarkReadAsync(int notificationId, string userId)
        {
            var notification = await VisibleNotifications(userId)
                .Include(n => n.Comment)
                .FirstOrDefaultAsync(n => n.Id == notificationId);
            if (notification == null) return null;

            notification.IsRead = true;
            await _context.SaveChangesAsync();
            return notification;
        }

        public Task MarkAllReadAsync(string userId) =>
            _context.Notifications
                .Where(n => n.AppUserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));

        // Silinmiş yoruma veya yayından kalkmış ilana ait bildirimler gösterilmez
        private IQueryable<Notification> VisibleNotifications(string userId) =>
            _context.Notifications.Where(n => n.AppUserId == userId
                && (n.CommentId == null || (!n.Comment!.IsDeleted && n.Comment.Listing!.IsApproved)));
    }
}
