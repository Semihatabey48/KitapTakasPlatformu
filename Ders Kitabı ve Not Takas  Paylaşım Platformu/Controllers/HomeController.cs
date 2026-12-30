using System.Diagnostics;
using System.Security.Claims;
using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using KitapTakasPlatformu.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Controllers
{
    public class HomeController : Controller
    {
        private readonly IListingService _listingService;
        private readonly ApplicationDbContext _context;
        private readonly ICommentService _commentService;
        private readonly IListingPhotoStorage _photoStorage;
        private readonly ITradeOfferService _offerService;

        public HomeController(IListingService listingService, ApplicationDbContext context, ICommentService commentService, IListingPhotoStorage photoStorage, ITradeOfferService offerService)
        {
            _listingService = listingService;
            _context = context;
            _commentService = commentService;
            _photoStorage = photoStorage;
            _offerService = offerService;
        }

        public async Task<IActionResult> Index(int? departmentId, int? courseId, ListingType? type, string? search, int page = 1)
        {
            int pageSize = 6;
            page = Math.Clamp(page, 1, 100_000);
            var (items, totalCount) = await _listingService.GetApprovedListingsAsync(departmentId, courseId, type, search, page, pageSize);

            ViewBag.Departments = new SelectList(await _context.Departments.ToListAsync(), "Id", "Name", departmentId);
            ViewBag.Courses = new SelectList(await _context.Courses.ToListAsync(), "Id", "Name", courseId);

            ViewBag.SelectedDepartment = departmentId;
            ViewBag.SelectedCourse = courseId;
            ViewBag.SelectedType = type;
            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            ViewBag.TotalCount = totalCount;
            ViewBag.CommentCounts = await _commentService.GetCountsAsync(items.Select(x => x.Id));

            return View(items);
        }

        // İlan Detay Sayfası
        public async Task<IActionResult> Details(int id)
        {
            var listing = await _listingService.GetByIdAsync(id);
            if (listing == null || (!listing.IsApproved && !User.IsInRole("Admin") && listing.AppUserId != CurrentUserId))
                return NotFound();

            return View(listing);
        }

        // Öğrenci Yeni İlan Ekleme (GET)
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateCoursesAsync(null);
            return View(new ListingFormViewModel());
        }

        // Öğrenci Yeni İlan Ekleme (POST)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ListingFormViewModel model)
        {
            await ValidateListingFormAsync(model, keptPhotoCount: 0);
            var newFiles = await SavePhotosAsync(model);

            if (!ModelState.IsValid)
            {
                await PopulateCoursesAsync(model.CourseId);
                return View(model);
            }

            var listing = new Listing
            {
                AppUserId = CurrentUserId!,
                IsApproved = User.IsInRole("Admin"),
                CreatedAt = DateTime.Now
            };
            ApplyForm(listing, model, newFiles);

            try
            {
                await _listingService.AddAsync(listing);
            }
            catch
            {
                _photoStorage.Delete(newFiles);
                throw;
            }

            TempData["Success"] = listing.IsApproved
                ? "İlanınız yayınlandı."
                : "İlanınız alındı! Admin onayından sonra vitrinde yayınlanacaktır.";

            return RedirectToAction(nameof(Index));
        }

        // Öğrencinin Kendi İlanını Düzenlemesi (GET)
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var listing = await _listingService.GetByIdAsync(id);
            if (listing == null || listing.AppUserId != CurrentUserId) return NotFound();

            await PopulateCoursesAsync(listing.CourseId);
            return View(new ListingFormViewModel
            {
                Id = listing.Id,
                Title = listing.Title,
                Description = listing.Description,
                Type = listing.Type,
                CourseId = listing.CourseId,
                CustomCourseName = listing.CustomCourseName,
                ExistingPhotos = listing.Photos.ToList()
            });
        }

        // Öğrencinin Kendi İlanını Düzenlemesi (POST)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ListingFormViewModel model)
        {
            var listing = await _listingService.GetByIdAsync(id);
            if (listing == null || listing.AppUserId != CurrentUserId) return NotFound();

            var removed = listing.Photos.Where(p => model.RemovePhotoIds.Contains(p.Id)).ToList();

            await ValidateListingFormAsync(model, listing.Photos.Count - removed.Count);
            var newFiles = await SavePhotosAsync(model);

            if (!ModelState.IsValid)
            {
                model.ExistingPhotos = listing.Photos.ToList();
                await PopulateCoursesAsync(model.CourseId);
                return View(model);
            }

            foreach (var photo in removed) listing.Photos.Remove(photo);
            ApplyForm(listing, model, newFiles);

            // Onaydan sonra içerik değiştirilerek denetim atlatılmasın
            bool changed = _context.ChangeTracker.HasChanges();
            if (changed && !User.IsInRole("Admin")) listing.IsApproved = false;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                _photoStorage.Delete(newFiles);
                throw;
            }
            _photoStorage.Delete(removed.Select(p => p.FileName));

            TempData["Success"] = !changed ? "Değişiklik yapılmadı."
                : listing.IsApproved ? "İlanınız güncellendi."
                : "İlanınız güncellendi. Admin onayından sonra yeniden vitrinde görünecek.";

            return RedirectToAction(nameof(MyListings));
        }

        // Müsait / Rezerve / Takaslandı (içerik değişmediği için yeniden onay gerekmez)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int id, ListingStatus status)
        {
            if (!ModelState.IsValid || !Enum.IsDefined(status)) return BadRequest();

            var listing = await _context.Listings.FirstOrDefaultAsync(x => x.Id == id && x.AppUserId == CurrentUserId);
            if (listing == null) return NotFound();

            // Takastaki iki ilanın durumu birlikte değişmeli
            if (await _offerService.HasActiveTradeAsync(id))
            {
                TempData["Error"] = "Bu ilan için süren bir takas var. Takas Tekliflerim sayfasından tamamlayın veya vazgeçin.";
                return RedirectToAction(nameof(MyListings));
            }

            listing.Status = status;
            await _context.SaveChangesAsync();
            TempData["Success"] = "İlan durumu güncellendi.";
            return RedirectToAction(nameof(MyListings));
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        private async Task PopulateCoursesAsync(int? selectedId)
        {
            var courses = await _context.Courses
                .Include(c => c.Department)
                .OrderBy(c => c.Department!.Name)
                .ThenBy(c => c.Name)
                .ToListAsync();

            ViewBag.Courses = new SelectList(courses.Select(c => new
            {
                c.Id,
                Display = $"{c.Name} ({c.Department?.Name})"
            }), "Id", "Display", selectedId);
        }

        private async Task ValidateListingFormAsync(ListingFormViewModel model, int keptPhotoCount)
        {
            if (model.CourseId != null && !await _context.Courses.AnyAsync(c => c.Id == model.CourseId))
                ModelState.AddModelError(nameof(model.CourseId), "Geçersiz ders seçildi.");

            if (keptPhotoCount + model.Photos.Count > ListingPhotoStorage.MaxPhotos)
                ModelState.AddModelError(nameof(model.Photos), $"Bir ilanda en fazla {ListingPhotoStorage.MaxPhotos} fotoğraf olabilir.");
        }

        // Form geçerliyse yeni fotoğrafları kaydeder
        private async Task<List<string>> SavePhotosAsync(ListingFormViewModel model)
        {
            if (!ModelState.IsValid) return new();

            var (fileNames, error) = await _photoStorage.SaveAsync(model.Photos);
            if (error != null) ModelState.AddModelError(nameof(model.Photos), error);
            return fileNames;
        }

        private static void ApplyForm(Listing listing, ListingFormViewModel model, List<string> newFiles)
        {
            listing.Title = model.Title;
            listing.Description = model.Description;
            listing.Type = model.Type!.Value;
            listing.CourseId = model.CourseId;
            listing.CustomCourseName = model.CustomCourseName;
            foreach (var fileName in newFiles)
                listing.Photos.Add(new ListingPhoto { FileName = fileName });
        }

        // Öğrencinin Kendi İlanları
        [Authorize]
        public async Task<IActionResult> MyListings()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var myListings = await _context.Listings
                .Include(x => x.Course)
                .ThenInclude(c => c!.Department)
                .Where(x => x.AppUserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return View(myListings);
        }

        // Öğrencinin Kendi İlanını Silmesi (AJAX)
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> DeleteMyListing(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var listing = await _context.Listings.FirstOrDefaultAsync(x => x.Id == id && x.AppUserId == userId);

            if (listing == null)
                return Json(new { success = false, message = "İlan bulunamadı veya silme yetkiniz yok." });

            if (await _offerService.HasActiveTradeAsync(id))
                return Json(new { success = false, message = "Bu ilan için süren bir takas var. Önce Takas Tekliflerim sayfasından tamamlayın veya vazgeçin." });

            await _listingService.DeleteAsync(id);
            return Json(new { success = true, message = "İlanınız başarıyla silindi." });
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}