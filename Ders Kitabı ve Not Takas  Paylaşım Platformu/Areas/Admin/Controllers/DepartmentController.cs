using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DepartmentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DepartmentController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var departments = await _context.Departments
                .Include(d => d.Courses)
                .OrderBy(d => d.Name)
                .ToListAsync();

            return View(departments);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Department model)
        {
            model.Name = (model.Name ?? string.Empty).Trim();

            if (ModelState.IsValid)
            {
                bool exists = await _context.Departments
                    .AnyAsync(d => d.Name.ToLower() == model.Name.ToLower());

                if (exists)
                {
                    ModelState.AddModelError(nameof(Department.Name), "Bu isimde bir bölüm zaten mevcut.");
                    return View(model);
                }

                _context.Departments.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"\"{model.Name}\" bölümü başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var department = await _context.Departments.FindAsync(id);
            if (department == null) return NotFound();

            return View(department);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Department model)
        {
            if (id != model.Id) return NotFound();

            model.Name = (model.Name ?? string.Empty).Trim();

            if (ModelState.IsValid)
            {
                var department = await _context.Departments.FindAsync(id);
                if (department == null) return NotFound();

                bool exists = await _context.Departments
                    .AnyAsync(d => d.Id != id && d.Name.ToLower() == model.Name.ToLower());

                if (exists)
                {
                    ModelState.AddModelError(nameof(Department.Name), "Bu isimde başka bir bölüm zaten mevcut.");
                    return View(model);
                }

                department.Name = model.Name;
                await _context.SaveChangesAsync();

                TempData["Success"] = $"\"{department.Name}\" bölümü güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var department = await _context.Departments
                .Include(d => d.Courses)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null)
                return Json(new { success = false, message = "Bölüm bulunamadı." });

            int courseCount = department.Courses.Count;
            int listingCount = await _context.Listings
                .CountAsync(l => l.Course != null && l.Course.DepartmentId == id);

            if (courseCount > 0 || listingCount > 0)
            {
                string detail = listingCount > 0
                    ? $"bu bölüme bağlı {courseCount} ders ve {listingCount} ilan bulunmaktadır."
                    : $"bu bölüme bağlı {courseCount} ders bulunmaktadır.";

                return Json(new
                {
                    success = false,
                    message = $"Bu bölüm silinemez çünkü {detail} Önce bağlı kayıtları kaldırınız."
                });
            }

            _context.Departments.Remove(department);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"\"{department.Name}\" bölümü kalıcı olarak silindi." });
        }
    }
}
