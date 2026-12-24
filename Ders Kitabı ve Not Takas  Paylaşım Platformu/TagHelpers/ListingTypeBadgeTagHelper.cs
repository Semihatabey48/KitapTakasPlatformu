using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace KitapTakasPlatformu.TagHelpers
{
    [HtmlTargetElement("listing-type-badge")]
    public class ListingTypeBadgeTagHelper : TagHelper
    {
        public ListingType Type { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "span";
            output.TagMode = TagMode.StartTagAndEndTag;

            var (cssClass, iconClass, label) = Type switch
            {
                ListingType.DersKitabi => ("badge bg-primary bg-opacity-10 text-primary", "fa-solid fa-book", "Ders Kitabı"),
                ListingType.DersNotu => ("badge bg-success bg-opacity-10 text-success", "fa-solid fa-file-lines", "Ders Notu"),
                ListingType.OkumaKitabi => ("badge bg-info bg-opacity-10 text-dark", "fa-solid fa-book-open", "Okuma Kitabı"),
                _ => ("badge bg-secondary bg-opacity-10 text-dark", "fa-solid fa-tag", Type.ToString())
            };

            output.Attributes.SetAttribute("class", cssClass);
            output.Content.SetHtmlContent($"<i class=\"{iconClass} me-1\"></i>{label}");
        }
    }
}
