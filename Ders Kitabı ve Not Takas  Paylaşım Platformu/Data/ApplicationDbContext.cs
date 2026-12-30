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