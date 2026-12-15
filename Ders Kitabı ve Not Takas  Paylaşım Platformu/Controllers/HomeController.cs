using System.Diagnostics;
using System.Security.Claims;
using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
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

        public HomeController(IListingService listingService, ApplicationDbContext context)
        {
            _listingService = listingService;
            _context = context;
        }

        public async Task<IActionResult> Index(int? departmentId, int? courseId, ListingType? type, string? search, int page = 1)
        {
            int pageSize = 6;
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

            return View(items);
        }

        // İlan Detay Sayfası
        public async Task<IActionResult> Details(int id)
        {
            var listing = await _listingService.GetByIdAsync(id);
            if (listing == null || (!listing.IsApproved && !User.IsInRole("Admin")))
                return NotFound();

            return View(listing);
        }

        // Öğrenci Yeni İlan Ekleme (GET)
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Create()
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
            }), "Id", "Display");

            return View();
        }

        // Öğrenci Yeni İlan Ekleme (POST)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Listing model)
        {
            ModelState.Remove("AppUserId");
            ModelState.Remove("AppUser");
            ModelState.Remove("Course");

            if (!ModelState.IsValid)
            {
                var courses = await _context.Courses.Include(c => c.Department).ToListAsync();
                ViewBag.Courses = new SelectList(courses.Select(c => new
                {
                    c.Id,
                    Display = $"{c.Code} - {c.Name} ({c.Department?.Name})"
                }), "Id", "Display", model.CourseId);
                return View(model);
            }

            model.AppUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            model.IsApproved = User.IsInRole("Admin");
            model.CreatedAt = DateTime.Now;

            await _listingService.AddAsync(model);
            TempData["Success"] = model.IsApproved
                ? "İlanınız yayınlandı."
                : "İlanınız alındı! Admin onayından sonra vitrinde yayınlanacaktır.";

            return RedirectToAction(nameof(Index));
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