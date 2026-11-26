
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using backend.Data;
using backend.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace backend.Tests;

// Prevent database tests from running in parallel with other collections.
[CollectionDefinition("Product Database Tests", DisableParallelization = true)]
public class ProductDatabaseTestCollection
{
}

[Collection("Product Database Tests")]
public class ProductsApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string TestDatabaseName =
        "inventory_management_integration_test";

    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public ProductsApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // TEST ISOLATION
    private async Task ClearProductsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var databaseName = db.Database.GetDbConnection().Database;

        Assert.Equal(TestDatabaseName, databaseName);

        await db.Products.ExecuteDeleteAsync();
    }

    // TEST HELPER
    // Create a product and return its actual database ID.
    private async Task<int> CreateProductAsync()
    {
        var product = new
        {
            name = "Integration Test Product",
            sku = $"TEST-{Guid.NewGuid():N}",
            unitPrice = 12.50m,
            quantity = 20,
            categoryId = (int?)null
        };

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            product);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("id").GetInt32();
    }

    // GET: api/products
    [Fact]
    public async Task GetProducts_ReturnsOk()
    {
        await ClearProductsAsync();

        var response = await _client.GetAsync(
            "/api/products?page=1&pageSize=10");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    // GET: api/products/{id}
    [Fact]
    public async Task GetProduct_ExistingId_ReturnsOk()
    {
        await ClearProductsAsync();

        var productId = await CreateProductAsync();

        var response = await _client.GetAsync(
            $"/api/products/{productId}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            productId,
            body.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task GetProduct_NotFound_ReturnsNotFound()
    {
        await ClearProductsAsync();

        var response = await _client.GetAsync(
            $"/api/products/{int.MaxValue}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // GET VALIDATION
    [Fact]
    public async Task GetProducts_InvalidPage_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var response = await _client.GetAsync(
            "/api/products?page=0");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetProducts_InvalidPageSize_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var response = await _client.GetAsync(
            "/api/products?pageSize=101");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetProducts_NegativeMinPrice_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var response = await _client.GetAsync(
            "/api/products?minPrice=-1");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetProducts_MinPriceGreaterThanMaxPrice_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var response = await _client.GetAsync(
            "/api/products?minPrice=100&maxPrice=50");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetProducts_InvalidSortBy_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var response = await _client.GetAsync(
            "/api/products?sortBy=invalidField");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task GetProducts_InvalidSortOrder_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var response = await _client.GetAsync(
            "/api/products?sortOrder=invalid");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // POST: api/products
    [Fact]
    public async Task CreateProduct_ValidData_ReturnsCreated()
    {
        await ClearProductsAsync();

        var product = new
        {
            name = "Integration Test Product",
            sku = $"TEST-{Guid.NewGuid():N}",
            unitPrice = 12.50m,
            quantity = 20,
            categoryId = (int?)null
        };

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            product);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            product.name,
            body.GetProperty("name").GetString());

        Assert.Equal(
            product.sku,
            body.GetProperty("sku").GetString());

        Assert.True(
            body.GetProperty("id").GetInt32() > 0);
    }

    [Fact]
    public async Task CreateProduct_DuplicateSku_ReturnsConflict()
    {
        await ClearProductsAsync();

        var sku = $"DUP-{Guid.NewGuid():N}";

        var product = new
        {
            name = "Duplicate SKU Test Product",
            sku,
            unitPrice = 15.00m,
            quantity = 5,
            categoryId = (int?)null
        };

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/products",
            product);

        Assert.Equal(
            HttpStatusCode.Created,
            firstResponse.StatusCode);

        var duplicateProduct = new
        {
            name = "Another Product",
            sku,
            unitPrice = 20.00m,
            quantity = 10,
            categoryId = (int?)null
        };

        var duplicateResponse = await _client.PostAsJsonAsync(
            "/api/products",
            duplicateProduct);

        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateResponse.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_InvalidCategory_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var product = new
        {
            name = "Invalid Category Test",
            sku = $"CAT-{Guid.NewGuid():N}",
            unitPrice = 10.00m,
            quantity = 5,
            categoryId = int.MaxValue
        };

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            product);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_NegativeUnitPrice_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var product = new
        {
            name = "Invalid Price Product",
            sku = $"PRICE-{Guid.NewGuid():N}",
            unitPrice = -10.00m,
            quantity = 5,
            categoryId = (int?)null
        };

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            product);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_NegativeQuantity_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var product = new
        {
            name = "Invalid Quantity Product",
            sku = $"QTY-{Guid.NewGuid():N}",
            unitPrice = 10.00m,
            quantity = -5,
            categoryId = (int?)null
        };

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            product);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_MissingName_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var product = new
        {
            name = "",
            sku = $"NAME-{Guid.NewGuid():N}",
            unitPrice = 10.00m,
            quantity = 5,
            categoryId = (int?)null
        };

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            product);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // PUT: api/products/{id}
    [Fact]
    public async Task UpdateProduct_ValidData_ReturnsNoContent()
    {
        await ClearProductsAsync();

        var productId = await CreateProductAsync();

        var updatedProduct = new
        {
            name = "Updated Product",
            sku = $"UPDATED-{Guid.NewGuid():N}",
            unitPrice = 35.00m,
            quantity = 50,
            categoryId = (int?)null
        };

        var response = await _client.PutAsJsonAsync(
            $"/api/products/{productId}",
            updatedProduct);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        // Verify the updated data.
        var getResponse = await _client.GetAsync(
            $"/api/products/{productId}");

        Assert.Equal(
            HttpStatusCode.OK,
            getResponse.StatusCode);

        var body = await getResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            updatedProduct.name,
            body.GetProperty("name").GetString());

        Assert.Equal(
            updatedProduct.sku,
            body.GetProperty("sku").GetString());

        Assert.Equal(
            updatedProduct.unitPrice,
            body.GetProperty("unitPrice").GetDecimal());

        Assert.Equal(
            updatedProduct.quantity,
            body.GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task UpdateProduct_NotFound_ReturnsNotFound()
    {
        await ClearProductsAsync();

        var product = new
        {
            name = "Updated Product",
            sku = $"UPDATE-{Guid.NewGuid():N}",
            unitPrice = 25.00m,
            quantity = 15,
            categoryId = (int?)null
        };

        var response = await _client.PutAsJsonAsync(
            $"/api/products/{int.MaxValue}",
            product);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task UpdateProduct_NegativeUnitPrice_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        var productId = await CreateProductAsync();

        var updatedProduct = new
        {
            name = "Invalid Updated Product",
            sku = $"UPDATE-{Guid.NewGuid():N}",
            unitPrice = -10.00m,
            quantity = 5,
            categoryId = (int?)null
        };

        var response = await _client.PutAsJsonAsync(
            $"/api/products/{productId}",
            updatedProduct);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // DELETE: api/products/{id}
    [Fact]
    public async Task DeleteProduct_ExistingId_ReturnsNoContent()
    {
        await ClearProductsAsync();

        var productId = await CreateProductAsync();

        var response = await _client.DeleteAsync(
            $"/api/products/{productId}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        // Verify the product no longer exists.
        var getResponse = await _client.GetAsync(
            $"/api/products/{productId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteProduct_NotFound_ReturnsNotFound()
    {
        await ClearProductsAsync();

        var response = await _client.DeleteAsync(
            $"/api/products/{int.MaxValue}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }
}
