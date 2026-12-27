
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using backend.Data;
using backend.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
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

    // These JWT values must match the values used in AuthApiTests.
    private const string TestJwtIssuer =
        "InventoryManagementSystem.Tests";

    private const string TestJwtAudience =
        "InventoryManagementSystem.Tests.Client";

    private const string TestJwtSigningKey =
        "InventoryTestJwtSigningKey32Byte";

    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public ProductsApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();

        // Default role for product integration tests.
        // STAFF can read, create, and update products.
        SetBearerToken("STAFF");
    }

    // =========================================================
    // JWT TEST HELPER
    // =========================================================

    private void SetBearerToken(string role)
    {
        var token = CreateJwtToken(role);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    private static string CreateJwtToken(string role)
    {
        var now = DateTime.UtcNow;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "123"),
            new(ClaimTypes.NameIdentifier, "123"),
            new(ClaimTypes.Name, "Integration Test User"),
            new(ClaimTypes.Email, "product-test@example.com"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, role)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(TestJwtSigningKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestJwtIssuer,
            audience: TestJwtAudience,
            claims: claims,
            notBefore: now.AddMinutes(-1),
            expires: now.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // =========================================================
    // TEST DATABASE ISOLATION
    // =========================================================


    private async Task ClearProductsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        // Validate Host, Port, and Database before deleting anything.
        TestDatabaseSafety.Validate(
            db.Database.GetConnectionString());

        await db.Products.ExecuteDeleteAsync();
    }


    // =========================================================
    // TEST HELPER
    // Create a product and return its actual database ID.
    // =========================================================

    private async Task<int> CreateProductAsync()
    {
        // Creating products is allowed for STAFF.
        SetBearerToken("STAFF");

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

    // =========================================================
    // GET: api/products
    // =========================================================

    [Fact]
    public async Task GetProducts_ReturnsOk()
    {
        await ClearProductsAsync();

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

        var response = await _client.GetAsync(
            $"/api/products/{int.MaxValue}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // =========================================================
    // GET VALIDATION
    // =========================================================

    [Fact]
    public async Task GetProducts_InvalidPage_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

        var response = await _client.GetAsync(
            "/api/products?sortOrder=invalid");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // =========================================================
    // POST: api/products
    // =========================================================

    [Fact]
    public async Task CreateProduct_ValidData_ReturnsCreated()
    {
        await ClearProductsAsync();

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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
    public async Task CreateProduct_QuantityFieldIgnored_StartsAtZero()
    {
        await ClearProductsAsync();

        SetBearerToken("STAFF");

        var product = new
        {
            name = "Quantity Ignored Product",
            sku = $"QTY-{Guid.NewGuid():N}",
            unitPrice = 10.00m,
            quantity = -5,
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
            0,
            body.GetProperty("quantity").GetInt32());
    }
    [Fact]
    public async Task CreateProduct_MissingName_ReturnsBadRequest()
    {
        await ClearProductsAsync();

        SetBearerToken("STAFF");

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

    // =========================================================
    // PUT: api/products/{id}
    // =========================================================

    [Fact]
    public async Task UpdateProduct_ValidData_PreservesExistingQuantity()
    {
        await ClearProductsAsync();

        var productId = await CreateProductAsync();

        SetBearerToken("STAFF");

        // Capture the original quantity before updating.
        var beforeResponse = await _client.GetAsync(
            $"/api/products/{productId}");

        Assert.Equal(
            HttpStatusCode.OK,
            beforeResponse.StatusCode);

        var beforeBody = await beforeResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var originalQuantity = beforeBody
            .GetProperty("quantity")
            .GetInt32();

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

        // Quantity must remain unchanged.
        Assert.Equal(
            originalQuantity,
            body.GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task UpdateProduct_NotFound_ReturnsNotFound()
    {
        await ClearProductsAsync();

        SetBearerToken("STAFF");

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

        SetBearerToken("STAFF");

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

    // =========================================================
    // DELETE: api/products/{id}
    // DELETE requires MANAGER or ADMIN.
    // =========================================================

    [Fact]
    public async Task DeleteProduct_ExistingId_ReturnsNoContent()
    {
        await ClearProductsAsync();

        // STAFF creates the product.
        var productId = await CreateProductAsync();

        // MANAGER is authorized to delete products.
        SetBearerToken("MANAGER");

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

        SetBearerToken("MANAGER");

        var response = await _client.DeleteAsync(
            $"/api/products/{int.MaxValue}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }
}
