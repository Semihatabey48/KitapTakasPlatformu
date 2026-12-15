using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly UserManager<AppUser> _userManager;

        public UserController(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();
            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            ViewBag.AdminUserIds = admins.Select(a => a.Id).ToHashSet();
            ViewBag.CurrentUserId = _userManager.GetUserId(User);

            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleAdmin(string id)
        {
            if (string.IsNullOrEmpty(id))
                return Json(new { success = false, message = "Geçersiz kullanıcı." });

            var currentUserId = _userManager.GetUserId(User);
            if (id == currentUserId)
                return Json(new { success = false, message = "Kendi admin yetkinizi kaldıramazsınız." });

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                await _userManager.RemoveFromRoleAsync(user, "Admin");
                return Json(new { success = true, message = $"{user.FullName} kullanıcısının Admin yetkisi kaldırıldı." });
            }
            else
            {
                await _userManager.AddToRoleAsync(user, "Admin");
                return Json(new { success = true, message = $"{user.FullName} artık Admin olarak atandı." });
            }
        }
    }
}