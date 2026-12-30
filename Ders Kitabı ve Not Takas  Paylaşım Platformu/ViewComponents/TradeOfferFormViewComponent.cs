using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KitapTakasPlatformu.ViewComponents
{
    // Offerable null ise ziyaretçi giriş yapmamıştır
    public record TradeOfferFormModel(int ListingId, List<Listing>? Offerable);

    public class TradeOfferFormViewComponent : ViewComponent
    {
        private readonly ITradeOfferService _offerService;

        public TradeOfferFormViewComponent(ITradeOfferService offerService)
        {
            _offerService = offerService;
        }

        public async Task<IViewComponentResult> InvokeAsync(Listing listing)
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!listing.IsApproved || listing.Status != ListingStatus.Musait || listing.AppUserId == userId)
                return Content(string.Empty);

            return View(new TradeOfferFormModel(listing.Id,
                userId == null ? null : await _offerService.GetOfferableListingsAsync(userId)));
        }
    }
}
