
using backend.DTOs;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services;
using Xunit;

namespace backend.Tests;

public class ProductServiceTests
{
    private readonly FakeProductRepository _repository;
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _repository = new FakeProductRepository();
        _service = new ProductService(_repository);
    }

    // =========================================================
    // GET ALL
    // =========================================================

    [Fact]
    public async Task GetAllAsync_ReturnsMappedProductsAndPagination()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Laptop",
            SKU = "LAP-001",
            UnitPrice = 1200,
            Quantity = 10
        });

        _repository.TotalCount = 25;

        var result = await _service.GetAllAsync(
            2, 10, null, null, null, null, null, "id", "asc");

        Assert.Single(result.Items);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(3, result.TotalPages);

        Assert.Equal(1, result.Items[0].Id);
        Assert.Equal("Laptop", result.Items[0].Name);
        Assert.Equal("LAP-001", result.Items[0].SKU);
        Assert.Equal(1200, result.Items[0].UnitPrice);
        Assert.Equal(10, result.Items[0].Quantity);
    }

    // =========================================================
    // GET BY ID
    // =========================================================

    [Fact]
    public async Task GetByIdAsync_ExistingProduct_ReturnsProduct()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Laptop",
            SKU = "LAP-001",
            UnitPrice = 1200,
            Quantity = 10
        });

        var result = await _service.GetByIdAsync(1);

        Assert.Equal(1, result.Id);
        Assert.Equal("Laptop", result.Name);
        Assert.Equal("LAP-001", result.SKU);
        Assert.Equal(1200, result.UnitPrice);
        Assert.Equal(10, result.Quantity);
    }

    [Fact]
    public async Task GetByIdAsync_ProductDoesNotExist_ThrowsException()
    {
        await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _service.GetByIdAsync(999));
    }

    // =========================================================
    // CREATE
    // =========================================================

    [Fact]
    public async Task CreateAsync_ValidData_CreatesProduct()
    {
        var dto = new ProductCreateDto
        {
            Name = "Keyboard",
            SKU = "KEY-001",
            UnitPrice = 50,
            Quantity = 20
        };

        var result = await _service.CreateAsync(dto);

        Assert.Equal(1, result.Id);
        Assert.Equal("Keyboard", result.Name);
        Assert.Equal("KEY-001", result.SKU);
        Assert.Equal(50, result.UnitPrice);
        Assert.Equal(20, result.Quantity);
        Assert.Null(result.CategoryId);

        Assert.Single(_repository.Products);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task CreateAsync_DuplicateSku_ThrowsException()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Existing Product",
            SKU = "DUP-001",
            UnitPrice = 100,
            Quantity = 10
        });

        var dto = new ProductCreateDto
        {
            Name = "New Product",
            SKU = "DUP-001",
            UnitPrice = 200,
            Quantity = 5
        };

        await Assert.ThrowsAsync<DuplicateSkuException>(
            () => _service.CreateAsync(dto));

        Assert.Single(_repository.Products);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task CreateAsync_SkuWithDifferentCase_ThrowsDuplicateException()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Existing Product",
            SKU = "SKU-001",
            UnitPrice = 100,
            Quantity = 10
        });

        var dto = new ProductCreateDto
        {
            Name = "New Product",
            SKU = "sku-001",
            UnitPrice = 200,
            Quantity = 5
        };

        await Assert.ThrowsAsync<DuplicateSkuException>(
            () => _service.CreateAsync(dto));

        Assert.Single(_repository.Products);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task CreateAsync_CategoryDoesNotExist_ThrowsException()
    {
        var dto = new ProductCreateDto
        {
            Name = "Monitor",
            SKU = "MON-001",
            UnitPrice = 300,
            Quantity = 5,
            CategoryId = 999
        };

        await Assert.ThrowsAsync<CategoryNotFoundException>(
            () => _service.CreateAsync(dto));

        Assert.Empty(_repository.Products);
        Assert.Equal(0, _repository.SaveChangesCount);
    }
    [Fact]
    public async Task CreateAsync_SkuWithSurroundingSpaces_ThrowsDuplicateException()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Rice",
            SKU = "ABC-001",
            UnitPrice = 2,
            Quantity = 10
        });

        var dto = new ProductCreateDto
        {
            Name = "Rice New",
            SKU = " ABC-001 ",
            UnitPrice = 3,
            Quantity = 5
        };

        await Assert.ThrowsAsync<DuplicateSkuException>(
            () => _service.CreateAsync(dto));

        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_KeepingOwnSkuWithDifferentCase_UpdatesSuccessfully()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Rice",
            SKU = "ABC-001",
            UnitPrice = 2,
            Quantity = 10
        });

        var dto = new ProductUpdateDto
        {
            Name = "Rice Updated",
            SKU = "abc-001",
            UnitPrice = 3,
            Quantity = 20
        };

        await _service.UpdateAsync(1, dto);

        Assert.Equal("abc-001", _repository.Products[0].SKU);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task CreateAsync_ExistingCategory_CreatesProduct()
    {
        _repository.ExistingCategoryIds.Add(10);

        var dto = new ProductCreateDto
        {
            Name = "Monitor",
            SKU = "MON-001",
            UnitPrice = 300,
            Quantity = 5,
            CategoryId = 10
        };

        var result = await _service.CreateAsync(dto);

        Assert.Equal(10, result.CategoryId);
        Assert.Single(_repository.Products);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    // =========================================================
    // UPDATE
    // =========================================================

    [Fact]
    public async Task UpdateAsync_ValidData_UpdatesProduct()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Old Name",
            SKU = "OLD-001",
            UnitPrice = 100,
            Quantity = 5
        });

        var dto = new ProductUpdateDto
        {
            Name = "New Name",
            SKU = "NEW-001",
            UnitPrice = 200,
            Quantity = 15
        };

        await _service.UpdateAsync(1, dto);

        var updatedProduct = _repository.Products[0];

        Assert.Equal("New Name", updatedProduct.Name);
        Assert.Equal("NEW-001", updatedProduct.SKU);
        Assert.Equal(200, updatedProduct.UnitPrice);
        Assert.Equal(15, updatedProduct.Quantity);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_KeepingOwnSku_UpdatesProductSuccessfully()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Old Laptop",
            SKU = "LAP-001",
            UnitPrice = 1000,
            Quantity = 10
        });

        var dto = new ProductUpdateDto
        {
            Name = "Updated Laptop",
            SKU = "LAP-001",
            UnitPrice = 1200,
            Quantity = 15
        };

        await _service.UpdateAsync(1, dto);

        var updatedProduct = _repository.Products[0];

        Assert.Equal("Updated Laptop", updatedProduct.Name);
        Assert.Equal("LAP-001", updatedProduct.SKU);
        Assert.Equal(1200, updatedProduct.UnitPrice);
        Assert.Equal(15, updatedProduct.Quantity);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ProductDoesNotExist_ThrowsException()
    {
        var dto = new ProductUpdateDto
        {
            Name = "Product",
            SKU = "PRO-001",
            UnitPrice = 100,
            Quantity = 5
        };

        await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _service.UpdateAsync(999, dto));

        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateSku_ThrowsException()
    {
        _repository.Products.AddRange(
            new Product
            {
                Id = 1,
                Name = "Product One",
                SKU = "SKU-001",
                UnitPrice = 100,
                Quantity = 10
            },
            new Product
            {
                Id = 2,
                Name = "Product Two",
                SKU = "SKU-002",
                UnitPrice = 200,
                Quantity = 20
            });

        var dto = new ProductUpdateDto
        {
            Name = "Updated Product",
            SKU = "SKU-002",
            UnitPrice = 150,
            Quantity = 15
        };

        await Assert.ThrowsAsync<DuplicateSkuException>(
            () => _service.UpdateAsync(1, dto));

        Assert.Equal("SKU-001", _repository.Products[0].SKU);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_CategoryDoesNotExist_ThrowsException()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Laptop",
            SKU = "LAP-001",
            UnitPrice = 1000,
            Quantity = 10
        });

        var dto = new ProductUpdateDto
        {
            Name = "Updated Laptop",
            SKU = "LAP-001",
            UnitPrice = 1200,
            Quantity = 15,
            CategoryId = 999
        };

        await Assert.ThrowsAsync<CategoryNotFoundException>(
            () => _service.UpdateAsync(1, dto));

        Assert.Equal("Laptop", _repository.Products[0].Name);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ExistingCategory_UpdatesProduct()
    {
        _repository.ExistingCategoryIds.Add(10);

        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Laptop",
            SKU = "LAP-001",
            UnitPrice = 1000,
            Quantity = 10
        });

        var dto = new ProductUpdateDto
        {
            Name = "Updated Laptop",
            SKU = "LAP-001",
            UnitPrice = 1200,
            Quantity = 15,
            CategoryId = 10
        };

        await _service.UpdateAsync(1, dto);

        Assert.Equal(10, _repository.Products[0].CategoryId);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    // =========================================================
    // DELETE
    // =========================================================

    [Fact]
    public async Task DeleteAsync_ExistingProduct_DeletesProduct()
    {
        _repository.Products.Add(new Product
        {
            Id = 1,
            Name = "Laptop",
            SKU = "LAP-001",
            UnitPrice = 1000,
            Quantity = 10
        });

        await _service.DeleteAsync(1);

        Assert.Empty(_repository.Products);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task DeleteAsync_ProductDoesNotExist_ThrowsException()
    {
        await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _service.DeleteAsync(999));

        Assert.Equal(0, _repository.SaveChangesCount);
    }
}

// =============================================================
// FAKE PRODUCT REPOSITORY
// =============================================================

internal sealed class FakeProductRepository : IProductRepository
{
    public List<Product> Products { get; } = [];

    public HashSet<int> ExistingCategoryIds { get; } = [];

    public int TotalCount { get; set; }

    public int SaveChangesCount { get; private set; }

    public Task<(IReadOnlyList<Product> Items, int TotalCount)> GetAllAsync(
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
        IReadOnlyList<Product> items = Products.ToList();

        var totalCount = TotalCount == 0
            ? Products.Count
            : TotalCount;

        return Task.FromResult((items, totalCount));
    }

    public Task<Product?> GetByIdAsync(int id)
    {
        var product = Products.FirstOrDefault(p => p.Id == id);

        return Task.FromResult(product);
    }


    public Task<bool> SkuExistsAsync(
        string sku,
        int? excludeProductId = null)
    {
        string normalizedSku = sku.Trim();

        var exists = Products.Any(p =>
            string.Equals(
                p.SKU.Trim(),
                normalizedSku,
                StringComparison.OrdinalIgnoreCase) &&
            (!excludeProductId.HasValue ||
             p.Id != excludeProductId.Value));

        return Task.FromResult(exists);
    }


    public Task<bool> CategoryExistsAsync(int categoryId)
    {
        return Task.FromResult(
            ExistingCategoryIds.Contains(categoryId));
    }

    public Task AddAsync(Product product)
    {
        Products.Add(product);

        return Task.CompletedTask;
    }

    public void Delete(Product product)
    {
        Products.Remove(product);
    }

    public Task<int> SaveChangesAsync()
    {
        SaveChangesCount++;

        var nextId = Products.Count == 0
            ? 1
            : Products.Max(p => p.Id) + 1;

        foreach (var product in Products.Where(p => p.Id == 0))
        {
            product.Id = nextId++;
        }

        return Task.FromResult(1);
    }
}
