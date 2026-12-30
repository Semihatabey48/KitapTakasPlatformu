using System.Security.Claims;
using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Controllers
{
    [Authorize]
    public class FavoriteController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FavoriteController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            var userId = UserId;
            var favorites = await _context.Favorites
                .AsNoTracking()
                .Include(f => f.Listing!.AppUser)
                .Include(f => f.Listing!.Course!.Department)
                .Include(f => f.Listing!.Photos.OrderBy(p => p.Id))
                .Where(f => f.AppUserId == userId && f.Listing!.IsApproved)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
            return View(favorites.Select(f => f.Listing!).ToList());
        }

        // AJAX (bkz. wwwroot/js/site.js)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            var userId = UserId;
            if (await _context.Favorites.Where(f => f.AppUserId == userId && f.ListingId == id).ExecuteDeleteAsync() > 0)
                return Json(new { favorite = false });

            if (!await _context.Listings.AnyAsync(l => l.Id == id && l.IsApproved)) return NotFound();

            _context.Favorites.Add(new Favorite { AppUserId = userId, ListingId = id });
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Çift tıklamada kayıt zaten eklenmiş olabilir
                if (!await _context.Favorites.AnyAsync(f => f.AppUserId == userId && f.ListingId == id)) throw;
            }
            return Json(new { favorite = true });
        }
    }
}
