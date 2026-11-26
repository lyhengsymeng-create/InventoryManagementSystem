
using backend.Models;

namespace backend.Repositories.Interfaces;

public interface IProductRepository
{
    // Read
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetAllAsync(
        int page,
        int pageSize,
        string? name,
        string? sku,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        string sortBy,
        string sortOrder);

    Task<Product?> GetByIdAsync(int id);

    // Check
    Task<bool> SkuExistsAsync(
        string sku,
        int? excludeProductId = null);

    Task<bool> CategoryExistsAsync(int categoryId);

    // Write
    Task AddAsync(Product product);

    void Delete(Product product);

    Task<int> SaveChangesAsync();
}
