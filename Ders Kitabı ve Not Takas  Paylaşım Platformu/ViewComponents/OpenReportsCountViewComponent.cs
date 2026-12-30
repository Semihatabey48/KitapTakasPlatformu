using KitapTakasPlatformu.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.ViewComponents
{
    public class OpenReportsCountViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public OpenReportsCountViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync() =>
            View(await _context.Reports.CountAsync(r => !r.IsResolved));
    }
}
