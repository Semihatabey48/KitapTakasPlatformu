using System.Security.Claims;
using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Controllers
{
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProfileController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Herkese açık profil: e-posta ve öğrenci numarası gösterilmez
        public async Task<IActionResult> Index(string? id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            id ??= currentUserId;
            if (id == null) return Challenge();

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            var listings = await _context.Listings
                .AsNoTracking()
                .Include(l => l.AppUser)
                .Include(l => l.Course).ThenInclude(c => c!.Department)
                .Include(l => l.Photos.OrderBy(p => p.Id))
                .Where(l => l.AppUserId == id && l.IsApproved && l.Status != ListingStatus.Takaslandi)
                .OrderByDescending(l => l.CreatedAt)
                .Take(30)
                .ToListAsync();

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Include(r => r.Reviewer)
                .Where(r => r.ReviewedUserId == id)
                .OrderByDescending(r => r.Id)
                .Take(50)
                .ToListAsync();

            return View(new ProfileViewModel(user, listings, reviews, id == currentUserId));
        }

        // Tamamlanan takastan sonra karşı tarafı puanlama (id: teklif)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(int id, int stars, string? comment)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            TempData["Error"] = await AddReviewAsync(id, stars, comment, userId);
            if (TempData["Error"] == null) TempData["Success"] = "Değerlendirmeniz kaydedildi.";
            return RedirectToAction("Index", "Offer");
        }

        private async Task<string?> AddReviewAsync(int offerId, int stars, string? comment, string userId)
        {
            comment = comment?.Replace("\r\n", "\n").Trim();
            if (stars is < 1 or > 5) return "Lütfen 1 ile 5 arasında puan seçin.";
            if (comment?.Length > Models.Review.MaxLength) return $"Yorum en fazla {Models.Review.MaxLength} karakter olabilir.";

            var offer = await _context.TradeOffers
                .Where(o => o.Id == offerId && o.Status == TradeOfferStatus.Tamamlandi)
                .Select(o => new { ReceiverId = o.Listing!.AppUserId, SenderId = o.OfferedListing!.AppUserId })
                .FirstOrDefaultAsync();
            if (offer == null || (offer.ReceiverId != userId && offer.SenderId != userId))
                return "Yalnızca tamamladığınız takasları değerlendirebilirsiniz.";
            if (await _context.Reviews.AnyAsync(r => r.TradeOfferId == offerId && r.ReviewerId == userId))
                return "Bu takası zaten değerlendirdiniz.";

            var reviewedUserId = offer.ReceiverId == userId ? offer.SenderId : offer.ReceiverId;
            _context.Reviews.Add(new Review
            {
                TradeOfferId = offerId,
                ReviewerId = userId,
                ReviewedUserId = reviewedUserId,
                Stars = stars,
                Comment = string.IsNullOrEmpty(comment) ? null : comment
            });
            _context.Notifications.Add(new Notification
            {
                AppUserId = reviewedUserId,
                Type = NotificationType.DegerlendirmeGeldi,
                TradeOfferId = offerId
            });
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Aynı anda iki gönderimde benzersiz indeks ikincisini reddeder
                return "Değerlendirme kaydedilemedi. Bu takası zaten değerlendirmiş olabilirsiniz.";
            }
            return null;
        }
    }
}
