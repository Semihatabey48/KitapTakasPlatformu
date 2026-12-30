using System.Security.Claims;
using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Controllers
{
    [Authorize]
    public class ReportController : Controller
    {
        private const int MaxReportsPerDay = 20;

        private readonly ApplicationDbContext _context;

        public ReportController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpGet]
        public async Task<IActionResult> Create(int? listingId, int? commentId, string? userId)
        {
            var target = await FindTargetAsync(listingId, commentId, userId);
            if (target == null) return NotFound();

            return View(new ReportFormViewModel
            {
                ListingId = listingId,
                CommentId = commentId,
                UserId = userId,
                TargetDescription = target.TargetText
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReportFormViewModel model)
        {
            var report = await FindTargetAsync(model.ListingId, model.CommentId, model.UserId);
            if (report == null) return NotFound();

            var reporterId = UserId;
            var mine = _context.Reports.Where(r => r.ReporterId == reporterId);
            if (await mine.AnyAsync(r => !r.IsResolved && r.ReportedUserId == report.ReportedUserId
                && r.ListingId == report.ListingId && r.CommentId == report.CommentId))
                ModelState.AddModelError("", "Bunu zaten şikayet ettiniz, inceleniyor.");

            var since = DateTime.Now.AddDays(-1);
            if (await mine.CountAsync(r => r.CreatedAt > since) >= MaxReportsPerDay)
                ModelState.AddModelError("", "Bugün için şikayet sınırına ulaştınız.");

            if (!ModelState.IsValid)
            {
                model.TargetDescription = report.TargetText;
                return View(model);
            }

            report.ReporterId = reporterId;
            report.Reason = model.Reason!.Value;
            report.Details = string.IsNullOrWhiteSpace(model.Details) ? null : model.Details.Trim();
            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Şikayetiniz alındı, yöneticiler inceleyecek.";
            return RedirectToAction("Index", "Home");
        }

        // Şikayet edilen içeriği bulur ve o anki metnini alır; kişi kendini şikayet edemez
        private async Task<Report?> FindTargetAsync(int? listingId, int? commentId, string? reportedUserId)
        {
            Report? report = null;
            if (commentId != null)
            {
                report = await _context.Comments
                    .Where(c => c.Id == commentId && !c.IsDeleted && c.Listing!.IsApproved)
                    .Select(c => new Report { ReportedUserId = c.AppUserId, ListingId = c.ListingId, CommentId = c.Id, TargetText = "Yorum: " + c.Body })
                    .AsNoTracking().FirstOrDefaultAsync();
            }
            else if (listingId != null)
            {
                report = await _context.Listings
                    .Where(l => l.Id == listingId && l.IsApproved)
                    .Select(l => new Report { ReportedUserId = l.AppUserId, ListingId = l.Id, TargetText = "İlan: " + l.Title + " - " + l.Description })
                    .AsNoTracking().FirstOrDefaultAsync();
            }
            else if (reportedUserId != null)
            {
                report = await _context.Users
                    .Where(u => u.Id == reportedUserId)
                    .Select(u => new Report { ReportedUserId = u.Id, TargetText = "Üye: " + u.FullName })
                    .AsNoTracking().FirstOrDefaultAsync();
            }

            if (report == null || report.ReportedUserId == UserId) return null;
            if (report.TargetText.Length > Report.MaxLength)
                report.TargetText = report.TargetText[..(Report.MaxLength - 3)] + "...";
            return report;
        }
    }
}
