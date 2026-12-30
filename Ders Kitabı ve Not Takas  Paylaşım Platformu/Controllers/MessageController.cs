using System.Security.Claims;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using KitapTakasPlatformu.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KitapTakasPlatformu.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private readonly IMessageService _messageService;
        private readonly UserManager<AppUser> _userManager;

        public MessageController(IMessageService messageService, UserManager<AppUser> userManager)
        {
            _messageService = messageService;
            _userManager = userManager;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index() => View(await _messageService.GetInboxAsync(UserId));

        // id: karşıdaki üye
        public async Task<IActionResult> With(string id)
        {
            var other = await _userManager.FindByIdAsync(id);
            if (other == null || other.Id == UserId) return NotFound();

            return View(new ConversationViewModel(other,
                await _messageService.GetConversationAsync(UserId, other.Id),
                await _messageService.HasBlockedAsync(UserId, other.Id)));
        }

        // Açık konuşmaya yeni gelen mesajlar (sayfadaki JavaScript düzenli olarak çağırır)
        [ResponseCache(NoStore = true)]
        public async Task<IActionResult> New(string id, int after) =>
            PartialView("_Messages", await _messageService.GetConversationAsync(UserId, id, after));

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string id, string? body)
        {
            if (await _userManager.FindByIdAsync(id) == null) return NotFound();

            var error = await _messageService.SendAsync(UserId, id, body);
            if (error != null)
            {
                TempData["Error"] = error;
                TempData["Draft"] = body?.Length <= Message.MaxLength ? body : null;
            }
            return RedirectToAction(nameof(With), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleBlock(string id)
        {
            if (id == UserId || await _userManager.FindByIdAsync(id) == null) return NotFound();

            await _messageService.ToggleBlockAsync(UserId, id);
            return RedirectToAction(nameof(With), new { id });
        }
    }
}
