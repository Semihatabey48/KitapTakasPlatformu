using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.ViewComponents
{
    public class UserRatingViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public UserRatingViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync(string userId)
        {
            var reviews = _context.Reviews.Where(r => r.ReviewedUserId == userId);
            return View(new UserRatingViewModel(await reviews.CountAsync(),
                await reviews.AverageAsync(r => (double?)r.Stars) ?? 0));
        }
    }
}
