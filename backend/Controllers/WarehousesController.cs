
using backend.DTOs.Warehouses;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/warehouses")]
[Authorize]
public sealed class WarehousesController : ControllerBase
{
    private readonly IWarehouseService _warehouseService;

    public WarehousesController(IWarehouseService warehouseService)
    {
        _warehouseService = warehouseService;
    }

    // All authenticated users can read warehouses.
    // Data access restrictions, if applicable, belong in the service layer.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarehouseResponseDto>>>
        GetAll(CancellationToken cancellationToken)
    {
        var warehouses = await _warehouseService.GetAllAsync(
            cancellationToken);

        return Ok(warehouses);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WarehouseResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var warehouse = await _warehouseService.GetByIdAsync(
            id,
            cancellationToken);

        return Ok(warehouse);
    }

    // Only ADMIN and MANAGER can create.
    [HttpPost]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<ActionResult<WarehouseResponseDto>> Create(
        [FromBody] CreateWarehouseRequestDto request,
        CancellationToken cancellationToken)
    {
        var warehouse = await _warehouseService.CreateAsync(
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = warehouse.Id },
            warehouse);
    }

    // Only ADMIN and MANAGER can update.
    [HttpPut("{id:int}")]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<ActionResult<WarehouseResponseDto>> Update(
        int id,
        [FromBody] UpdateWarehouseRequestDto request,
        CancellationToken cancellationToken)
    {
        var warehouse = await _warehouseService.UpdateAsync(
            id,
            request,
            cancellationToken);

        return Ok(warehouse);
    }

    // Only ADMIN and MANAGER can deactivate.
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        await _warehouseService.DeactivateAsync(
            id,
            cancellationToken);

        return NoContent();
    }
}
