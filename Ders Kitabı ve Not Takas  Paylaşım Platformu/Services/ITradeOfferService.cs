using KitapTakasPlatformu.Models;

namespace KitapTakasPlatformu.Services
{
    public interface ITradeOfferService
    {
        Task<List<TradeOffer>> GetForUserAsync(string userId, int take);

        // Kullanıcının takasta önerebileceği (yayında ve müsait) ilanları
        Task<List<Listing>> GetOfferableListingsAsync(string userId);

        // Aşağıdakiler başarılıysa null, değilse kullanıcıya gösterilecek mesajı döndürür
        Task<string?> CreateAsync(int listingId, int offeredListingId, string userId, string? message);
        Task<string?> AcceptAsync(int offerId, string userId);
        Task<string?> RejectAsync(int offerId, string userId);
        Task<string?> CancelAsync(int offerId, string userId);
        Task<string?> CompleteAsync(int offerId, string userId);

        Task<bool> HasActiveTradeAsync(int listingId);

        // İlanlar silinmeden önce tekliflerini siler, takastaki karşı ilanı yeniden müsait yapar
        Task RemoveForListingsAsync(IReadOnlyCollection<int> listingIds);
    }
}
