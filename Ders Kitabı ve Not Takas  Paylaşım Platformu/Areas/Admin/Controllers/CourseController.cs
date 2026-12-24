using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;

namespace KitapTakasPlatformu.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CourseController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CourseController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var courses = await _context.Courses
                .Include(c => c.Department)
                .Include(c => c.Listings)
                .OrderBy(c => c.Department != null ? c.Department.Name : "")
                .ThenBy(c => c.Name)
                .ToListAsync();

            return View(courses);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDepartmentsAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course model)
        {
            model.Name = (model.Name ?? string.Empty).Trim();
            model.Code = (model.Code ?? string.Empty).Trim().ToUpperInvariant();

            // Ders kodu formda opsiyonel; boşsa arka planda otomatik üretilir
            ModelState.Remove(nameof(Course.Code));

            if (model.DepartmentId <= 0)
            {
                ModelState.AddModelError(nameof(Course.DepartmentId), "Bölüm seçimi zorunludur.");
            }
            else if (!await _context.Departments.AnyAsync(d => d.Id == model.DepartmentId))
            {
                ModelState.AddModelError(nameof(Course.DepartmentId), "Geçersiz bölüm seçildi.");
            }

            if (ModelState.IsValid)
            {
                if (string.IsNullOrWhiteSpace(model.Code))
                {
                    var department = await _context.Departments.FindAsync(model.DepartmentId);
                    model.Code = await GenerateUniqueCodeAsync(department?.Name, model.Name);
                }
                else if (model.Code.Length > 20)
                {
                    ModelState.AddModelError(nameof(Course.Code), "Ders kodu en fazla 20 karakter olabilir.");
                    await PopulateDepartmentsAsync(model.DepartmentId);
                    return View(model);
                }

                _context.Courses.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"\"{model.Name}\" ({model.Code}) dersi başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateDepartmentsAsync(model.DepartmentId);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();

            await PopulateDepartmentsAsync(course.DepartmentId);
            return View(course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course model)
        {
            if (id != model.Id) return NotFound();

            model.Name = (model.Name ?? string.Empty).Trim();
            model.Code = (model.Code ?? string.Empty).Trim().ToUpperInvariant();

            ModelState.Remove(nameof(Course.Code));

            if (model.DepartmentId <= 0)
            {
                ModelState.AddModelError(nameof(Course.DepartmentId), "Bölüm seçimi zorunludur.");
            }
            else if (!await _context.Departments.AnyAsync(d => d.Id == model.DepartmentId))
            {
                ModelState.AddModelError(nameof(Course.DepartmentId), "Geçersiz bölüm seçildi.");
            }

            if (ModelState.IsValid)
            {
                var course = await _context.Courses.FindAsync(id);
                if (course == null) return NotFound();

                course.Name = model.Name;
                course.DepartmentId = model.DepartmentId;

                if (!string.IsNullOrWhiteSpace(model.Code))
                {
                    if (model.Code.Length > 20)
                    {
                        ModelState.AddModelError(nameof(Course.Code), "Ders kodu en fazla 20 karakter olabilir.");
                        await PopulateDepartmentsAsync(model.DepartmentId);
                        return View(model);
                    }
                    course.Code = model.Code;
                }
                else if (string.IsNullOrWhiteSpace(course.Code))
                {
                    var department = await _context.Departments.FindAsync(model.DepartmentId);
                    course.Code = await GenerateUniqueCodeAsync(department?.Name, model.Name);
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = $"\"{course.Name}\" ({course.Code}) dersi güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateDepartmentsAsync(model.DepartmentId);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var course = await _context.Courses
                .Include(c => c.Listings)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                return Json(new { success = false, message = "Ders bulunamadı." });

            if (course.Listings.Any())
            {
                return Json(new
                {
                    success = false,
                    message = $"Bu ders silinemez çünkü bağlı {course.Listings.Count} adet ilan bulunmaktadır. Önce ilgili ilanları kaldırınız."
                });
            }

            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"\"{course.Name}\" dersi kalıcı olarak silindi." });
        }

        private async Task PopulateDepartmentsAsync(int? selectedId = null)
        {
            var departments = await _context.Departments
                .OrderBy(d => d.Name)
                .ToListAsync();

            ViewBag.Departments = new SelectList(departments, "Id", "Name", selectedId);
        }

        private async Task<string> GenerateUniqueCodeAsync(string? departmentName, string courseName)
        {
            string source = !string.IsNullOrWhiteSpace(departmentName) ? departmentName : courseName;
            string prefix = ToAsciiPrefix(source, 3);
            if (string.IsNullOrWhiteSpace(prefix)) prefix = "DRS";

            int number = 101;
            string candidate;
            do
            {
                candidate = $"{prefix}-{number}";
                number++;
            }
            while (await _context.Courses.AnyAsync(c => c.Code == candidate));

            return candidate;
        }

        private static string ToAsciiPrefix(string input, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            var normalized = input
                .Replace('Ç', 'C').Replace('ç', 'c')
                .Replace('Ğ', 'G').Replace('ğ', 'g')
                .Replace('İ', 'I').Replace('ı', 'i')
                .Replace('Ö', 'O').Replace('ö', 'o')
                .Replace('Ş', 'S').Replace('ş', 's')
                .Replace('Ü', 'U').Replace('ü', 'u');

            var sb = new StringBuilder();
            foreach (char ch in normalized.Normalize(NormalizationForm.FormD))
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat != UnicodeCategory.NonSpacingMark && char.IsLetter(ch))
                {
                    sb.Append(char.ToUpperInvariant(ch));
                    if (sb.Length >= maxLength) break;
                }
            }

            return sb.ToString();
        }
    }
}
