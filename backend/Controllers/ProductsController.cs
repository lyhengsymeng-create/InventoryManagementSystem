        
using backend.DTOs;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using backend.Models;
namespace backend.Controllers;
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    // GET: api/products
    [HttpGet]
    public async Task<ActionResult<ProductListResponseDto>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? name = null,
        [FromQuery] string? sku = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] string sortBy = "id",
        [FromQuery] string sortOrder = "asc")
    {
        // 1. Validate pagination
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "Page must be >= 1 and pageSize must be between 1 and 100."
            });
        }

        // 2. Validate prices
        if ((minPrice.HasValue && minPrice.Value < 0) ||
            (maxPrice.HasValue && maxPrice.Value < 0))
        {
            return BadRequest(new
            {
                message = "Prices cannot be negative."
            });
        }

        if (minPrice.HasValue &&
            maxPrice.HasValue &&
            minPrice.Value > maxPrice.Value)
        {
            return BadRequest(new
            {
                message = "minPrice cannot be greater than maxPrice."
            });
        }

        // 3. Validate sort order
        if (!sortOrder.Equals("asc", StringComparison.OrdinalIgnoreCase) &&
            !sortOrder.Equals("desc", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "sortOrder must be 'asc' or 'desc'."
            });
        }

        // 4. Validate sort field
        var allowedSortFields = new[]
        {
            "id",
            "name",
            "sku",
            "unitprice",
            "quantity"
        };

        if (!allowedSortFields.Contains(
            sortBy.Trim(),
            StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "Invalid sortBy value."
            });
        }

        // 5. Delegate to Service
        var result = await _productService.GetAllAsync(
            page,
            pageSize,
            name?.Trim(),
            sku?.Trim(),
            categoryId,
            minPrice,
            maxPrice,
            sortBy.Trim(),
            sortOrder.Trim());

        return Ok(result);
    }

    // GET: api/products/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponseDto>> GetById(int id)
    {
        var product = await _productService.GetByIdAsync(id);

        return Ok(product);
    }

    // POST: api/products
    [HttpPost]
    public async Task<ActionResult<ProductResponseDto>> Create(
        [FromBody] ProductCreateDto dto)
    {
        var product = await _productService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            product);
    }

    // PUT: api/products/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] ProductUpdateDto dto)
    {
        await _productService.UpdateAsync(id, dto);

        return NoContent();
    }

    // DELETE: api/products/1
    [Authorize(Roles = $"{UserRoles.ADMIN},{UserRoles.MANAGER}")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _productService.DeleteAsync(id);

        return NoContent();
    }
}
