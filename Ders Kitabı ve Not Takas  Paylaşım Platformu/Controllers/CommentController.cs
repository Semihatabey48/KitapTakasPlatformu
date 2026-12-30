using System.Security.Claims;
using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KitapTakasPlatformu.Controllers
{
    [Authorize]
    public class CommentController : Controller
    {
        private readonly ICommentService _commentService;

        public CommentController(ICommentService commentService)
        {
            _commentService = commentService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int listingId, string? body, int? replyToId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var (commentId, error) = await _commentService.AddAsync(listingId, userId, body, replyToId);

            if (error != null) TempData["CommentError"] = error;

            return RedirectToAction("Details", "Home", new { id = listingId },
                commentId == null ? "yorumlar" : $"yorum-{commentId}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var listingId = await _commentService.DeleteAsync(id, userId, User.IsInRole("Admin"));
            if (listingId == null) return NotFound();

            return RedirectToAction("Details", "Home", new { id = listingId }, "yorumlar");
        }
    }
}
