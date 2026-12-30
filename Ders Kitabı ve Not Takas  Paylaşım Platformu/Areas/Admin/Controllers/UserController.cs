using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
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
        private readonly ApplicationDbContext _context;
        private readonly ICommentService _commentService;
        private readonly IListingPhotoStorage _photoStorage;
        private readonly ITradeOfferService _offerService;

        public UserController(UserManager<AppUser> userManager, ApplicationDbContext context, ICommentService commentService, IListingPhotoStorage photoStorage, ITradeOfferService offerService)
        {
            _userManager = userManager;
            _context = context;
            _commentService = commentService;
            _photoStorage = photoStorage;
            _offerService = offerService;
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

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return Json(new { success = false, message = "Geçersiz kullanıcı." });

            var currentUserId = _userManager.GetUserId(User);
            if (id == currentUserId)
                return Json(new { success = false, message = "Kendi hesabınızı silemezsiniz." });

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });

            // Hesap silinemezse içerikler de geri gelsin
            await using var transaction = await _context.Database.BeginTransactionAsync();

            await _commentService.DeleteAllForUserAsync(id);
            await _context.Messages.Where(m => m.SenderId == id || m.RecipientId == id).ExecuteDeleteAsync();
            await _context.UserBlocks.Where(b => b.BlockerId == id || b.BlockedId == id).ExecuteDeleteAsync();
            await _context.Favorites.Where(f => f.AppUserId == id).ExecuteDeleteAsync();
            await _context.Reviews.Where(r => r.ReviewerId == id || r.ReviewedUserId == id).ExecuteDeleteAsync();
            await _context.Reports.Where(r => r.ReporterId == id || r.ReportedUserId == id).ExecuteDeleteAsync();

            // Kullanıcının ilanlarını önce temizle (Foreign Key hatası almamak için)
            var userListings = await _context.Listings.Include(l => l.Photos).Where(l => l.AppUserId == id).ToListAsync();
            var photoFiles = userListings.SelectMany(l => l.Photos).Select(p => p.FileName).ToList();
            if (userListings.Any())
            {
                await _offerService.RemoveForListingsAsync(userListings.Select(l => l.Id).ToList());
                _context.Listings.RemoveRange(userListings);
                await _context.SaveChangesAsync();
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
                return Json(new { success = false, message = "Kullanıcı silinirken bir hata oluştu." });

            await transaction.CommitAsync();
            _photoStorage.Delete(photoFiles);

            return Json(new { success = true, message = $"{user.FullName} başarıyla silindi." });
        }
    }
}