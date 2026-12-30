using System.Security.Claims;
using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KitapTakasPlatformu.Controllers
{
    [Authorize]
    public class NotificationController : Controller
    {
        private readonly ICommentService _commentService;

        public NotificationController(ICommentService commentService)
        {
            _commentService = commentService;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index() =>
            View(await _commentService.GetNotificationsAsync(UserId, take: 50));

        // Bildirimi okundu yapıp ilgili yoruma veya teklife götürür
        public async Task<IActionResult> Open(int id)
        {
            var notification = await _commentService.MarkReadAsync(id, UserId);
            if (notification == null) return RedirectToAction(nameof(Index));

            if (notification.Type == Models.NotificationType.DegerlendirmeGeldi)
                return RedirectToAction("Index", "Profile");

            if (notification.TradeOfferId != null)
                return RedirectToAction("Index", "Offer", null, $"teklif-{notification.TradeOfferId}");

            return RedirectToAction("Details", "Home",
                new { id = notification.Comment!.ListingId }, $"yorum-{notification.CommentId}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            await _commentService.MarkAllReadAsync(UserId);
            return RedirectToAction(nameof(Index));
        }
    }
}
