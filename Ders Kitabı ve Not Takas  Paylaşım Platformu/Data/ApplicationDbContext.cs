using KitapTakasPlatformu.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Data
{
    public class ApplicationDbContext : IdentityDbContext<AppUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Department> Departments { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Listing> Listings { get; set; }
        public DbSet<ListingPhoto> ListingPhotos { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<TradeOffer> TradeOffers { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<UserBlock> UserBlocks { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Report> Reports { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Cascade delete çakışmalarını önlemek için ilişkileri netleştiriyoruz
            builder.Entity<Course>()
                .HasOne(c => c.Department)
                .WithMany(d => d.Courses)
                .HasForeignKey(c => c.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Listing>()
                .HasOne(l => l.Course)
                .WithMany(c => c.Listings)
                .HasForeignKey(l => l.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Listing>()
                .HasOne(l => l.AppUser)
                .WithMany(u => u.Listings)
                .HasForeignKey(l => l.AppUserId)
                .OnDelete(DeleteBehavior.Cascade);

            // İlan silinince yorumları da silinir. Kullanıcı ve yanıt ilişkilerinde SQL Server
            // "multiple cascade paths" hatası verdiği için cascade yok (bkz. CommentService.DeleteAllForUserAsync)
            builder.Entity<Comment>(e =>
            {
                e.HasOne(c => c.Listing).WithMany()
                    .HasForeignKey(c => c.ListingId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(c => c.AppUser).WithMany()
                    .HasForeignKey(c => c.AppUserId).OnDelete(DeleteBehavior.NoAction);
                e.HasOne(c => c.ParentComment).WithMany(c => c.Replies)
                    .HasForeignKey(c => c.ParentCommentId).OnDelete(DeleteBehavior.NoAction);
            });

            // Kullanıcıya bağlı ilişkilerde cascade yok (SQL Server "multiple cascade paths");
            // hesap silinirken Admin/UserController temizler
            builder.Entity<Message>(e =>
            {
                e.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.NoAction);
                e.HasOne(m => m.Recipient).WithMany().HasForeignKey(m => m.RecipientId).OnDelete(DeleteBehavior.NoAction);
                e.HasIndex(m => new { m.RecipientId, m.IsRead });
            });

            builder.Entity<UserBlock>(e =>
            {
                e.HasKey(b => new { b.BlockerId, b.BlockedId });
                e.HasOne<AppUser>().WithMany().HasForeignKey(b => b.BlockerId).OnDelete(DeleteBehavior.NoAction);
                e.HasOne<AppUser>().WithMany().HasForeignKey(b => b.BlockedId).OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<Favorite>(e =>
            {
                e.HasKey(f => new { f.AppUserId, f.ListingId });
                e.HasOne<AppUser>().WithMany().HasForeignKey(f => f.AppUserId).OnDelete(DeleteBehavior.NoAction);
                e.HasOne(f => f.Listing).WithMany().HasForeignKey(f => f.ListingId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Review>(e =>
            {
                e.HasOne(r => r.TradeOffer).WithMany().HasForeignKey(r => r.TradeOfferId).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(r => r.Reviewer).WithMany().HasForeignKey(r => r.ReviewerId).OnDelete(DeleteBehavior.NoAction);
                e.HasOne(r => r.ReviewedUser).WithMany().HasForeignKey(r => r.ReviewedUserId).OnDelete(DeleteBehavior.NoAction);
                e.HasIndex(r => new { r.TradeOfferId, r.ReviewerId }).IsUnique().HasFilter("[TradeOfferId] IS NOT NULL");
            });

            builder.Entity<Report>(e =>
            {
                e.HasOne(r => r.Reporter).WithMany().HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.NoAction);
                e.HasOne(r => r.ReportedUser).WithMany().HasForeignKey(r => r.ReportedUserId).OnDelete(DeleteBehavior.NoAction);
            });

            // Teklif iki ilana bağlı olduğu için cascade kullanılamıyor (bkz. TradeOfferService.RemoveForListingsAsync)
            builder.Entity<TradeOffer>(e =>
            {
                e.HasOne(o => o.Listing).WithMany()
                    .HasForeignKey(o => o.ListingId).OnDelete(DeleteBehavior.NoAction);
                e.HasOne(o => o.OfferedListing).WithMany()
                    .HasForeignKey(o => o.OfferedListingId).OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<Notification>(e =>
            {
                e.HasOne(n => n.TradeOffer).WithMany()
                    .HasForeignKey(n => n.TradeOfferId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(n => n.Comment).WithMany()
                    .HasForeignKey(n => n.CommentId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(n => n.AppUser).WithMany()
                    .HasForeignKey(n => n.AppUserId).OnDelete(DeleteBehavior.NoAction);
            });
        }
    }
}