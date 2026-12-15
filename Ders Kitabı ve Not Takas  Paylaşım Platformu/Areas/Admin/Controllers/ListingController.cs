using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KitapTakasPlatformu.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ListingController : Controller
    {
        private readonly IListingService _listingService;
        private readonly ApplicationDbContext _context;

        public ListingController(IListingService listingService, ApplicationDbContext context)
        {
            _listingService = listingService;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var listings = await _listingService.GetAllListingsForAdminAsync();
            return View(listings);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var listing = await _listingService.GetByIdAsync(id);
            if (listing == null) return NotFound();

            return View(listing);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Listing model)
        {
            var listing = await _listingService.GetByIdAsync(model.Id);
            if (listing == null) return NotFound();

            listing.Title = model.Title;
            listing.Description = model.Description;
            listing.Type = model.Type;
            listing.CustomUniversityName = model.CustomUniversityName;
            listing.CustomCourseName = model.CustomCourseName;
            listing.IsApproved = model.IsApproved;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Approve(int id)
        {
            bool result = await _listingService.ApproveAsync(id);
            if (!result)
                return Json(new { success = false, message = "İlan bulunamadı." });

            return Json(new { success = true, message = "İlanın yayın durumu güncellendi." });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            bool result = await _listingService.DeleteAsync(id);
            if (!result)
                return Json(new { success = false, message = "İlan bulunamadı." });

            return Json(new { success = true, message = "İlan kalıcı olarak silindi." });
        }
    }
}