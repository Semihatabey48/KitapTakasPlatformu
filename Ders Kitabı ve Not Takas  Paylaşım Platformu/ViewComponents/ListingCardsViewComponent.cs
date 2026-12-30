using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using KitapTakasPlatformu.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace KitapTakasPlatformu.ViewComponents
{
    // Vitrin, favoriler ve profilde ortak kullanılan ilan kartları
    public class ListingCardsViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        private readonly ICommentService _commentService;

        public ListingCardsViewComponent(ApplicationDbContext context, ICommentService commentService)
        {
            _context = context;
            _commentService = commentService;
        }

        public async Task<IViewComponentResult> InvokeAsync(List<Listing> listings)
        {
            var ids = listings.Select(l => l.Id).ToList();
            var counts = await _commentService.GetCountsAsync(ids);
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            var favorites = userId == null
                ? new List<int>()
                : await _context.Favorites
                    .Where(f => f.AppUserId == userId && ids.Contains(f.ListingId))
                    .Select(f => f.ListingId).ToListAsync();

            return View(listings.Select(l =>
                new ListingCardViewModel(l, counts.GetValueOrDefault(l.Id), favorites.Contains(l.Id))).ToList());
        }
    }
}
