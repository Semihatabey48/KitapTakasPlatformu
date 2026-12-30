using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using KitapTakasPlatformu.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KitapTakasPlatformu.ViewComponents
{
    public class ListingCommentsViewComponent : ViewComponent
    {
        private readonly ICommentService _commentService;

        public ListingCommentsViewComponent(ICommentService commentService)
        {
            _commentService = commentService;
        }

        public async Task<IViewComponentResult> InvokeAsync(Listing listing)
        {
            return View(new ListingCommentsViewModel
            {
                ListingId = listing.Id,
                ListingOwnerId = listing.AppUserId,
                IsApproved = listing.IsApproved,
                CurrentUserId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier),
                IsAdmin = UserClaimsPrincipal.IsInRole("Admin"),
                Comments = await _commentService.GetForListingAsync(listing.Id)
            });
        }
    }
}
