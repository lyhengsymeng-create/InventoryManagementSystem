
using backend.Exceptions;
using backend.DTOs;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Services;

public class ProductService : IProductService
{
    private const string NormalizedSkuIndex =
        "UX_Products_SKU_Normalized";

    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ProductListResponseDto> GetAllAsync(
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
        var (items, totalCount) = await _repository.GetAllAsync(
            page,
            pageSize,
            name,
            sku,
            categoryId,
            minPrice,
            maxPrice,
            sortBy,
            sortOrder);

        return new ProductListResponseDto
        {
            Items = items.Select(MapToResponse).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize)
        };
    }

    public async Task<ProductResponseDto> GetByIdAsync(int id)
    {
        var product = await _repository.GetByIdAsync(id);

        if (product is null)
        {
            throw new ProductNotFoundException(id);
        }

        return MapToResponse(product);
    }

    public async Task<ProductResponseDto> CreateAsync(
        ProductCreateDto dto)
    {
        string sku = dto.SKU.Trim();

        if (await _repository.SkuExistsAsync(sku))
        {
            throw new DuplicateSkuException(sku);
        }

        if (dto.CategoryId.HasValue &&
            !await _repository.CategoryExistsAsync(dto.CategoryId.Value))
        {
            throw new CategoryNotFoundException(dto.CategoryId.Value);
        }

        var product = new Product
        {
            Name = dto.Name,
            SKU = sku,
            UnitPrice = dto.UnitPrice,
            Quantity = dto.Quantity,
            CategoryId = dto.CategoryId
        };

        await _repository.AddAsync(product);
        await SaveChangesSafelyAsync(sku);

        return MapToResponse(product);
    }

    public async Task UpdateAsync(int id, ProductUpdateDto dto)
    {
        var product = await _repository.GetByIdAsync(id);

        if (product is null)
        {
            throw new ProductNotFoundException(id);
        }

        string sku = dto.SKU.Trim();

        if (await _repository.SkuExistsAsync(sku, id))
        {
            throw new DuplicateSkuException(sku);
        }

        if (dto.CategoryId.HasValue &&
            !await _repository.CategoryExistsAsync(dto.CategoryId.Value))
        {
            throw new CategoryNotFoundException(dto.CategoryId.Value);
        }

        product.Name = dto.Name;
        product.SKU = sku;
        product.UnitPrice = dto.UnitPrice;
        product.Quantity = dto.Quantity;
        product.CategoryId = dto.CategoryId;

        await SaveChangesSafelyAsync(sku);
    }

    public async Task DeleteAsync(int id)
    {
        var product = await _repository.GetByIdAsync(id);

        if (product is null)
        {
            throw new ProductNotFoundException(id);
        }

        _repository.Delete(product);
        await _repository.SaveChangesAsync();
    }

    private async Task SaveChangesSafelyAsync(string sku)
    {
        try
        {
            await _repository.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException postgresException
                  && postgresException.SqlState ==
                     PostgresErrorCodes.UniqueViolation
                  && postgresException.ConstraintName ==
                     NormalizedSkuIndex)
        {
            throw new DuplicateSkuException(sku);
        }
    }

    private static ProductResponseDto MapToResponse(Product product)
    {
        return new ProductResponseDto
        {
            Id = product.Id,
            Name = product.Name,
            SKU = product.SKU,
            UnitPrice = product.UnitPrice,
            Quantity = product.Quantity,
            CategoryId = product.CategoryId
        };
    }
}
