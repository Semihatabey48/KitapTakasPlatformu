using KitapTakasPlatformu.Models;

namespace KitapTakasPlatformu.ViewModels
{
    public class ListingCommentsViewModel
    {
        public int ListingId { get; set; }
        public string ListingOwnerId { get; set; } = string.Empty;
        public bool IsApproved { get; set; }
        public string? CurrentUserId { get; set; }
        public bool IsAdmin { get; set; }

        // Ana yorumlar; yanıtlar Comment.Replies içinde
        public List<Comment> Comments { get; set; } = new();

        public int VisibleCount =>
            Comments.Count(c => !c.IsDeleted) + Comments.Sum(c => c.Replies.Count(r => !r.IsDeleted));
    }

    public record CommentItemViewModel(Comment Comment, ListingCommentsViewModel Page)
    {
        public bool IsReply => Comment.ParentCommentId != null;
        public bool IsListingOwner => Comment.AppUserId == Page.ListingOwnerId;
        public bool CanReply => Page.CurrentUserId != null && Page.IsApproved;
        public bool CanReport => CanReply && Comment.AppUserId != Page.CurrentUserId;
        public bool CanDelete => Page.CurrentUserId != null
            && (Page.IsAdmin || Comment.AppUserId == Page.CurrentUserId);
    }
}
