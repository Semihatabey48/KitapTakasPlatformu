using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KitapTakasPlatformu.ViewComponents
{
    public class UnreadNotificationsViewComponent : ViewComponent
    {
        private readonly ICommentService _commentService;

        public UnreadNotificationsViewComponent(ICommentService commentService)
        {
            _commentService = commentService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            return View(userId == null ? 0 : await _commentService.GetUnreadCountAsync(userId));
        }
    }
}
