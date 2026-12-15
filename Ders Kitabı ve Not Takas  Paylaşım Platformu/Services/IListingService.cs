using KitapTakasPlatformu.Models;

namespace KitapTakasPlatformu.Services
{
    public interface IListingService
    {
        Task<(List<Listing> Items, int TotalCount)> GetApprovedListingsAsync(
            int? departmentId,
            int? courseId,
            ListingType? type,
            string? search,
            int page,
            int pageSize);

        Task<List<Listing>> GetAllListingsForAdminAsync();
        Task<Listing?> GetByIdAsync(int id);
        Task AddAsync(Listing listing);
        Task<bool> ApproveAsync(int id);
        Task<bool> DeleteAsync(int id);
    }
}