using System.Security.Claims;
using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Controllers
{
    [Authorize]
    public class OfferController : Controller
    {
        private readonly ITradeOfferService _offerService;
        private readonly ApplicationDbContext _context;

        public OfferController(ITradeOfferService offerService, ApplicationDbContext context)
        {
            _offerService = offerService;
            _context = context;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            var userId = UserId;
            ViewBag.ReviewedOfferIds = await _context.Reviews
                .Where(r => r.ReviewerId == userId && r.TradeOfferId != null)
                .Select(r => r.TradeOfferId!.Value)
                .ToListAsync();
            return View(await _offerService.GetForUserAsync(userId, take: 100));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int listingId, int offeredListingId, string? message)
        {
            var error = await _offerService.CreateAsync(listingId, offeredListingId, UserId, message);
            if (error != null)
            {
                TempData["OfferError"] = error;
                return RedirectToAction("Details", "Home", new { id = listingId });
            }

            TempData["Success"] = "Takas teklifiniz gönderildi. Yanıt gelince bildirim alacaksınız.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id) =>
            Result(await _offerService.AcceptAsync(id, UserId), "Teklifi kabul ettiniz. İki ilan da rezerve edildi.");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id) =>
            Result(await _offerService.RejectAsync(id, UserId), "Teklif reddedildi.");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id) =>
            Result(await _offerService.CancelAsync(id, UserId), "Tekliften vazgeçildi.");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id) =>
            Result(await _offerService.CompleteAsync(id, UserId), "Takas tamamlandı. İki ilan da vitrinden kaldırıldı.");

        private IActionResult Result(string? error, string success)
        {
            TempData[error == null ? "Success" : "Error"] = error ?? success;
            return RedirectToAction(nameof(Index));
        }
    }
}
