
using backend.DTOs;

namespace backend.Services.Interfaces;

public interface IProductService
{
    Task<ProductListResponseDto> GetAllAsync(
        int page,
        int pageSize,
        string? name,
        string? sku,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        string sortBy,
        string sortOrder);

    Task<ProductResponseDto> GetByIdAsync(int id);

    Task<ProductResponseDto> CreateAsync(ProductCreateDto dto);

    Task UpdateAsync(int id, ProductUpdateDto dto);

    Task DeleteAsync(int id);
}
