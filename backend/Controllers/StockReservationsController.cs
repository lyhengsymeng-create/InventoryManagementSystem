using System.Security.Claims;
using backend.DTOs.StockReservations;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/stock-reservations")]
[Authorize]
public class StockReservationsController : ControllerBase
{
    private readonly IStockReservationService _service;

    public StockReservationsController(
        IStockReservationService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
    }

    [HttpPost]
    [Authorize(Policy = "StockReservations.Create")]
    [ProducesResponseType(
        typeof(StockReservationResponseDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockReservationResponseDto>> Create(
        [FromBody] StockReservationCreateRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        var result = await _service.CreateAsync(
            request,
            currentUserId,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "StockReservations.Read")]
    [ProducesResponseType(
        typeof(StockReservationResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockReservationResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetByIdAsync(
            id,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:int}/release")]
    [Authorize(Policy = "StockReservations.Release")]
    [ProducesResponseType(
        typeof(StockReservationResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockReservationResponseDto>> Release(
        int id,
        [FromBody] StockReservationReleaseRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.ReleaseAsync(
            id,
            request,
            cancellationToken);

        return Ok(result);
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        userId = 0;

        var userIdValue =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return int.TryParse(userIdValue, out userId)
            && userId > 0;
    }
}