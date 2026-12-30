using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Services
{
    public record ConversationSummary(AppUser Other, Message Last, int UnreadCount);

    public interface IMessageService
    {
        Task<List<ConversationSummary>> GetInboxAsync(string userId);

        // afterId'den yeni mesajları (en fazla 200) döndürür, gelenleri okundu yapar
        Task<List<Message>> GetConversationAsync(string userId, string otherId, int afterId = 0);

        // Başarılıysa null, değilse kullanıcıya gösterilecek mesaj
        Task<string?> SendAsync(string userId, string recipientId, string? body);

        Task<int> GetUnreadCountAsync(string userId);
        Task<bool> HasBlockedAsync(string blockerId, string blockedId);
        Task ToggleBlockAsync(string userId, string otherId);
    }

    public class MessageService : IMessageService
    {
        private const int MaxMessagesPerMinute = 20;
        private const int PageSize = 200;

        private readonly ApplicationDbContext _context;

        public MessageService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<ConversationSummary>> GetInboxAsync(string userId)
        {
            var groups = await _context.Messages
                .Where(m => m.SenderId == userId || m.RecipientId == userId)
                .GroupBy(m => m.SenderId == userId ? m.RecipientId : m.SenderId)
                .Select(g => new
                {
                    OtherId = g.Key,
                    LastId = g.Max(m => m.Id),
                    Unread = g.Count(m => m.RecipientId == userId && !m.IsRead)
                })
                .OrderByDescending(g => g.LastId)
                .Take(100)
                .ToListAsync();

            var lastIds = groups.Select(g => g.LastId).ToList();
            var last = await _context.Messages
                .AsNoTracking()
                .Include(m => m.Sender)
                .Include(m => m.Recipient)
                .Where(m => lastIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id);

            return groups.Select(g =>
            {
                var message = last[g.LastId];
                return new ConversationSummary(
                    (message.SenderId == userId ? message.Recipient : message.Sender)!, message, g.Unread);
            }).ToList();
        }

        public async Task<List<Message>> GetConversationAsync(string userId, string otherId, int afterId = 0)
        {
            var messages = await _context.Messages
                .AsNoTracking()
                .Where(m => m.Id > afterId
                    && ((m.SenderId == userId && m.RecipientId == otherId)
                        || (m.SenderId == otherId && m.RecipientId == userId)))
                .OrderByDescending(m => m.Id)
                .Take(PageSize)
                .ToListAsync();
            messages.Reverse();

            if (messages.Any(m => m.RecipientId == userId && !m.IsRead))
            {
                int lastId = messages[^1].Id;
                await _context.Messages
                    .Where(m => m.SenderId == otherId && m.RecipientId == userId && !m.IsRead && m.Id <= lastId)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));
            }
            return messages;
        }

        public async Task<string?> SendAsync(string userId, string recipientId, string? body)
        {
            body = (body ?? string.Empty).Replace("\r\n", "\n").Trim();
            if (body.Length == 0) return "Mesaj boş olamaz.";
            if (body.Length > Message.MaxLength) return $"Mesaj en fazla {Message.MaxLength} karakter olabilir.";
            if (recipientId == userId) return "Kendinize mesaj gönderemezsiniz.";

            // Kimin engellediği belli edilmez
            if (await _context.UserBlocks.AnyAsync(b => (b.BlockerId == userId && b.BlockedId == recipientId)
                || (b.BlockerId == recipientId && b.BlockedId == userId)))
                return "Bu üyeyle mesajlaşılamıyor.";

            var since = DateTime.Now.AddMinutes(-1);
            if (await _context.Messages.CountAsync(m => m.SenderId == userId && m.CreatedAt > since) >= MaxMessagesPerMinute)
                return "Çok hızlı mesaj gönderiyorsunuz. Lütfen biraz bekleyin.";

            _context.Messages.Add(new Message { SenderId = userId, RecipientId = recipientId, Body = body });
            await _context.SaveChangesAsync();
            return null;
        }

        public Task<int> GetUnreadCountAsync(string userId) =>
            _context.Messages.CountAsync(m => m.RecipientId == userId && !m.IsRead);

        public Task<bool> HasBlockedAsync(string blockerId, string blockedId) =>
            _context.UserBlocks.AnyAsync(b => b.BlockerId == blockerId && b.BlockedId == blockedId);

        public async Task ToggleBlockAsync(string userId, string otherId)
        {
            int removed = await _context.UserBlocks
                .Where(b => b.BlockerId == userId && b.BlockedId == otherId)
                .ExecuteDeleteAsync();
            if (removed > 0) return;

            _context.UserBlocks.Add(new UserBlock { BlockerId = userId, BlockedId = otherId });
            await _context.SaveChangesAsync();
        }
    }
}
