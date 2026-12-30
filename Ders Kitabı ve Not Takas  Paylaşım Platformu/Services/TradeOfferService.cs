using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Services
{
    public class TradeOfferService : ITradeOfferService
    {
        private const int MaxPendingOffers = 20;
        private const string NotFoundMessage = "Teklif bulunamadı veya durumu değişmiş.";

        private readonly ApplicationDbContext _context;

        public TradeOfferService(ApplicationDbContext context)
        {
            _context = context;
        }

        public Task<List<TradeOffer>> GetForUserAsync(string userId, int take) =>
            _context.TradeOffers
                .AsNoTracking()
                .Include(o => o.Listing!).ThenInclude(l => l.AppUser)
                .Include(o => o.OfferedListing!).ThenInclude(l => l.AppUser)
                .Where(o => o.Listing!.AppUserId == userId || o.OfferedListing!.AppUserId == userId)
                // Yanıt bekleyen ve süren takaslar geçmişin altında kaybolmasın
                .OrderBy(o => o.Status == TradeOfferStatus.Bekliyor || o.Status == TradeOfferStatus.KabulEdildi ? 0 : 1)
                .ThenByDescending(o => o.Id)
                .Take(take)
                .ToListAsync();

        public Task<List<Listing>> GetOfferableListingsAsync(string userId) =>
            _context.Listings
                .AsNoTracking()
                .Where(l => l.AppUserId == userId && l.IsApproved && l.Status == ListingStatus.Musait)
                .OrderBy(l => l.Title)
                .ToListAsync();

        public async Task<string?> CreateAsync(int listingId, int offeredListingId, string userId, string? message)
        {
            message = message?.Replace("\r\n", "\n").Trim();
            if (message?.Length > TradeOffer.MaxMessageLength)
                return $"Mesaj en fazla {TradeOffer.MaxMessageLength} karakter olabilir.";

            var listing = await _context.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == listingId && l.IsApproved);
            if (listing == null) return "İlan bulunamadı veya yayında değil.";
            if (listing.AppUserId == userId) return "Kendi ilanınıza teklif veremezsiniz.";
            if (listing.Status != ListingStatus.Musait) return "Bu ilan şu anda takasa açık değil.";

            bool canOffer = await _context.Listings.AnyAsync(l => l.Id == offeredListingId && l.AppUserId == userId
                && l.IsApproved && l.Status == ListingStatus.Musait);
            if (!canOffer) return "Önerdiğiniz ilan yayında ve müsait olmalı.";

            var pending = _context.TradeOffers.Where(o => o.Status == TradeOfferStatus.Bekliyor);
            if (await pending.AnyAsync(o => (o.ListingId == listingId && o.OfferedListingId == offeredListingId)
                || (o.ListingId == offeredListingId && o.OfferedListingId == listingId)))
                return "Bu iki ilan için zaten yanıt bekleyen bir teklif var.";
            if (await pending.CountAsync(o => o.OfferedListing!.AppUserId == userId) >= MaxPendingOffers)
                return $"En fazla {MaxPendingOffers} bekleyen teklifiniz olabilir.";

            var offer = new TradeOffer
            {
                ListingId = listingId,
                OfferedListingId = offeredListingId,
                Message = string.IsNullOrEmpty(message) ? null : message
            };
            _context.TradeOffers.Add(offer);
            _context.Notifications.Add(new Notification
            {
                AppUserId = listing.AppUserId,
                Type = NotificationType.TeklifGeldi,
                TradeOffer = offer
            });
            await _context.SaveChangesAsync();
            return null;
        }

        public async Task<string?> AcceptAsync(int offerId, string userId)
        {
            var offer = await FindAsync(offerId);
            if (offer == null || offer.Listing!.AppUserId != userId) return NotFoundMessage;

            return await ChangeAsync(offer, TradeOfferStatus.Bekliyor, TradeOfferStatus.KabulEdildi,
                ListingStatus.Musait, ListingStatus.Rezerve,
                offer.OfferedListing!.AppUserId, NotificationType.TeklifKabulEdildi);
        }

        public async Task<string?> RejectAsync(int offerId, string userId)
        {
            var offer = await FindAsync(offerId);
            if (offer == null || offer.Listing!.AppUserId != userId) return NotFoundMessage;

            return await ChangeAsync(offer, TradeOfferStatus.Bekliyor, TradeOfferStatus.Reddedildi,
                null, null, offer.OfferedListing!.AppUserId, NotificationType.TeklifReddedildi);
        }

        // Bekleyen teklifi yapan geri çeker; kabul edilmiş takastan iki taraf da vazgeçebilir
        public async Task<string?> CancelAsync(int offerId, string userId)
        {
            var offer = await FindAsync(offerId);
            if (offer == null) return NotFoundMessage;

            if (offer.Status == TradeOfferStatus.Bekliyor && offer.OfferedListing!.AppUserId == userId)
                return await ChangeAsync(offer, TradeOfferStatus.Bekliyor, TradeOfferStatus.Vazgecildi, null, null, null, default);

            if (offer.Status == TradeOfferStatus.KabulEdildi && OtherParty(offer, userId) is { } other)
                return await ChangeAsync(offer, TradeOfferStatus.KabulEdildi, TradeOfferStatus.Vazgecildi,
                    ListingStatus.Rezerve, ListingStatus.Musait, other, NotificationType.TakastanVazgecildi);

            return NotFoundMessage;
        }

        public async Task<string?> CompleteAsync(int offerId, string userId)
        {
            var offer = await FindAsync(offerId);
            if (offer == null || OtherParty(offer, userId) is not { } other) return NotFoundMessage;

            return await ChangeAsync(offer, TradeOfferStatus.KabulEdildi, TradeOfferStatus.Tamamlandi,
                ListingStatus.Rezerve, ListingStatus.Takaslandi, other, NotificationType.TakasTamamlandi);
        }

        public Task<bool> HasActiveTradeAsync(int listingId) =>
            _context.TradeOffers.AnyAsync(o => o.Status == TradeOfferStatus.KabulEdildi
                && (o.ListingId == listingId || o.OfferedListingId == listingId));

        public async Task RemoveForListingsAsync(IReadOnlyCollection<int> listingIds)
        {
            var offers = _context.TradeOffers
                .Where(o => listingIds.Contains(o.ListingId) || listingIds.Contains(o.OfferedListingId));

            var active = await offers
                .Where(o => o.Status == TradeOfferStatus.KabulEdildi)
                .Select(o => new { o.ListingId, o.OfferedListingId })
                .ToListAsync();
            var partners = active.SelectMany(o => new[] { o.ListingId, o.OfferedListingId }).Except(listingIds).ToList();

            await _context.Listings
                .Where(l => partners.Contains(l.Id) && l.Status == ListingStatus.Rezerve)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, ListingStatus.Musait));
            await offers.ExecuteDeleteAsync();
        }

        private Task<TradeOffer?> FindAsync(int offerId) =>
            _context.TradeOffers
                .AsNoTracking()
                .Include(o => o.Listing)
                .Include(o => o.OfferedListing)
                .FirstOrDefaultAsync(o => o.Id == offerId);

        private static string? OtherParty(TradeOffer offer, string userId)
        {
            string receiver = offer.Listing!.AppUserId, sender = offer.OfferedListing!.AppUserId;
            return userId == receiver ? sender : userId == sender ? receiver : null;
        }

        // Teklifi ve iki ilanı birlikte değiştirir. Güncellemeler beklenen eski duruma bağlı olduğundan
        // aynı ilan için aynı anda iki teklif kabul edilse bile yalnızca biri geçerli olur.
        private async Task<string?> ChangeAsync(TradeOffer offer, TradeOfferStatus from, TradeOfferStatus to,
            ListingStatus? listingFrom, ListingStatus? listingTo, string? notifyUserId, NotificationType notification)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            int changed = await _context.TradeOffers
                .Where(o => o.Id == offer.Id && o.Status == from)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, to));
            if (changed != 1) return NotFoundMessage;

            if (listingTo != null)
            {
                bool accepting = to == TradeOfferStatus.KabulEdildi;
                int listings = await _context.Listings
                    .Where(l => (l.Id == offer.ListingId || l.Id == offer.OfferedListingId)
                        && l.Status == listingFrom && (!accepting || l.IsApproved))
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, listingTo.Value));

                // Kabulde iki ilan da uygun olmalı; değilse transaction geri alınır
                if (accepting && listings != 2)
                    return "İlanlardan biri artık müsait değil veya yayında değil, teklif kabul edilemedi.";
            }

            if (notifyUserId != null)
            {
                _context.Notifications.Add(new Notification
                {
                    AppUserId = notifyUserId,
                    Type = notification,
                    TradeOfferId = offer.Id
                });
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return null;
        }
    }
}
