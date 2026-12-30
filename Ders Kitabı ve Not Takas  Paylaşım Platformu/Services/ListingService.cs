using KitapTakasPlatformu.Data;
using KitapTakasPlatformu.Models;
using Microsoft.EntityFrameworkCore;

namespace KitapTakasPlatformu.Services
{
    public class ListingService : IListingService
    {
        private readonly ApplicationDbContext _context;
        private readonly IListingPhotoStorage _photoStorage;
        private readonly ITradeOfferService _offerService;

        public ListingService(ApplicationDbContext context, IListingPhotoStorage photoStorage, ITradeOfferService offerService)
        {
            _context = context;
            _photoStorage = photoStorage;
            _offerService = offerService;
        }

        public async Task<(List<Listing> Items, int TotalCount)> GetApprovedListingsAsync(
            int? departmentId,
            int? courseId,
            ListingType? type,
            string? search,
            int page,
            int pageSize)
        {
            var query = _context.Listings
                .Include(x => x.Course)
                    .ThenInclude(c => c!.Department)
                .Include(x => x.AppUser)
                .Include(x => x.Photos.OrderBy(p => p.Id))
                // Takaslanan ilanlar vitrinden düşer, bağlantısıyla açılmaya devam eder
                .Where(x => x.IsApproved && x.Status != ListingStatus.Takaslandi)
                .AsQueryable();

            if (departmentId.HasValue)
                query = query.Where(x => x.Course != null && x.Course.DepartmentId == departmentId.Value);

            if (courseId.HasValue)
                query = query.Where(x => x.CourseId == courseId.Value);

            if (type.HasValue)
                query = query.Where(x => x.Type == type.Value);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(x =>
                    x.Title.Contains(search) ||
                    x.Description.Contains(search) ||
                    (x.CustomCourseName != null && x.CustomCourseName.Contains(search)));

            int totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<List<Listing>> GetAllListingsForAdminAsync()
        {
            return await _context.Listings
                .Include(x => x.Course)
                    .ThenInclude(c => c!.Department)
                .Include(x => x.AppUser)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
        }

        public async Task<Listing?> GetByIdAsync(int id)
        {
            return await _context.Listings
                .Include(x => x.Course)
                    .ThenInclude(c => c!.Department)
                .Include(x => x.AppUser)
                .Include(x => x.Photos.OrderBy(p => p.Id))
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task AddAsync(Listing listing)
        {
            _context.Listings.Add(listing);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ApproveAsync(int id)
        {
            var listing = await _context.Listings.FindAsync(id);
            if (listing == null) return false;

            listing.IsApproved = !listing.IsApproved;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var listing = await _context.Listings
                .Include(x => x.Photos)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (listing == null) return false;

            var fileNames = listing.Photos.Select(p => p.FileName).ToList();
            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                await _offerService.RemoveForListingsAsync(new[] { id });
                _context.Listings.Remove(listing);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            _photoStorage.Delete(fileNames);
            return true;
        }
    }
}