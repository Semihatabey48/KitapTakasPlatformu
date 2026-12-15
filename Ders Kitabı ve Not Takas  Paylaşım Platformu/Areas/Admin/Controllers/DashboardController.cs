using KitapTakasPlatformu.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.DepartmentCount = await _context.Departments.CountAsync();
            ViewBag.CourseCount = await _context.Courses.CountAsync();
            ViewBag.PendingListingCount = await _context.Listings.CountAsync(x => !x.IsApproved);
            ViewBag.ApprovedListingCount = await _context.Listings.CountAsync(x => x.IsApproved);

            return View();
        }
    }
}