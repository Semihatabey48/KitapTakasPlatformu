using KitapTakasPlatformu.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.ViewComponents
{
    public class PendingListingsCountViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public PendingListingsCountViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            int pendingCount = await _context.Listings.CountAsync(l => !l.IsApproved);
            return View(pendingCount);
        }
    }
}
