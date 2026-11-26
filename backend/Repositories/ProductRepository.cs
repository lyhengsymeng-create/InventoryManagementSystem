
using backend.Data;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backend.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;

    public ProductRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)>
        GetAllAsync(
            int page,
            int pageSize,
            string? name,
            string? sku,
            int? categoryId,
            decimal? minPrice,
            decimal? maxPrice,
            string sortBy,
            string sortOrder)
    {
        IQueryable<Product> query =
            _context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, $"%{name}%"));
        }

        if (!string.IsNullOrWhiteSpace(sku))
        {
            query = query.Where(p =>
                EF.Functions.ILike(p.SKU, $"%{sku}%"));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p =>
                p.CategoryId == categoryId.Value);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(p =>
                p.UnitPrice >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(p =>
                p.UnitPrice <= maxPrice.Value);
        }

        int totalCount = await query.CountAsync();

        bool descending = sortOrder.Equals(
            "desc",
            StringComparison.OrdinalIgnoreCase);

        switch (sortBy.ToLowerInvariant())
        {
            case "name":
                query = descending
                    ? query.OrderByDescending(p => p.Name).ThenBy(p => p.Id)
                    : query.OrderBy(p => p.Name).ThenBy(p => p.Id);
                break;

            case "sku":
                query = descending
                    ? query.OrderByDescending(p => p.SKU).ThenBy(p => p.Id)
                    : query.OrderBy(p => p.SKU).ThenBy(p => p.Id);
                break;

            case "unitprice":
                query = descending
                    ? query.OrderByDescending(p => p.UnitPrice).ThenBy(p => p.Id)
                    : query.OrderBy(p => p.UnitPrice).ThenBy(p => p.Id);
                break;

            case "quantity":
                query = descending
                    ? query.OrderByDescending(p => p.Quantity).ThenBy(p => p.Id)
                    : query.OrderBy(p => p.Quantity).ThenBy(p => p.Id);
                break;

            default:
                query = descending
                    ? query.OrderByDescending(p => p.Id)
                    : query.OrderBy(p => p.Id);
                break;
        }

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<bool> SkuExistsAsync(
        string sku,
        int? excludeProductId = null)
    {
        string normalizedSku = sku.Trim().ToLower();

        var query = _context.Products
            .AsNoTracking()
            .Where(p =>
                p.SKU.Trim().ToLower() == normalizedSku);

        if (excludeProductId.HasValue)
        {
            query = query.Where(p =>
                p.Id != excludeProductId.Value);
        }

        return await query.AnyAsync();
    }

    public async Task<bool> CategoryExistsAsync(int categoryId)
    {
        return await _context.Categories
            .AnyAsync(c => c.Id == categoryId);
    }

    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
    }

    public void Delete(Product product)
    {
        _context.Products.Remove(product);
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }
}
