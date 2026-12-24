using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KitapTakasPlatformu.Helpers
{
    public static class ListingHtmlHelpers
    {
        public static IHtmlContent ListingStatusBadge(this IHtmlHelper htmlHelper, bool isApproved)
        {
            var html = isApproved
                ? "<span class=\"badge bg-success\"><i class=\"fa-solid fa-circle-check me-1\"></i>Yayında</span>"
                : "<span class=\"badge bg-warning text-dark\"><i class=\"fa-solid fa-clock me-1\"></i>Onay Bekliyor</span>";

            return new HtmlString(html);
        }
    }
}
