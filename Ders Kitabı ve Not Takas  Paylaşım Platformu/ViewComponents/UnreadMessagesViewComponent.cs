using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KitapTakasPlatformu.ViewComponents
{
    public class UnreadMessagesViewComponent : ViewComponent
    {
        private readonly IMessageService _messageService;

        public UnreadMessagesViewComponent(IMessageService messageService)
        {
            _messageService = messageService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            return View(userId == null ? 0 : await _messageService.GetUnreadCountAsync(userId));
        }
    }
}
