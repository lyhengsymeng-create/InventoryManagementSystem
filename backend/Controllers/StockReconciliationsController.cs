
using System.Security.Claims;
using backend.DTOs.StockReconciliations;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/stock-reconciliations")]
[Authorize]
public class StockReconciliationsController : ControllerBase
{
    private readonly IStockReconciliationService _stockReconciliationService;

    public StockReconciliationsController(
        IStockReconciliationService stockReconciliationService)
    {
        ArgumentNullException.ThrowIfNull(stockReconciliationService);

        _stockReconciliationService = stockReconciliationService;
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "StockReconciliations.Read")]
    [ProducesResponseType(
        typeof(StockReconciliationResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockReconciliationResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        bool canManageOthers = CanManageOthers();

        var result = await _stockReconciliationService.GetByIdAsync(
            id,
            currentUserId,
            canManageOthers,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "StockReconciliations.CreateDraft")]
    [ProducesResponseType(
        typeof(StockReconciliationResponseDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockReconciliationResponseDto>> CreateDraft(
        [FromBody] CreateStockReconciliationRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        var result = await _stockReconciliationService.CreateDraftAsync(
            request,
            currentUserId,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    [HttpPut("{id:int}/items/{itemId:int}/count")]
    [Authorize(Policy = "StockReconciliations.UpdateCount")]
    [ProducesResponseType(
        typeof(StockReconciliationResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockReconciliationResponseDto>> UpdateCount(
        int id,
        int itemId,
        [FromBody] UpdateStockReconciliationCountRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        bool canManageOthers = CanManageOthers();

        var result = await _stockReconciliationService.UpdateCountAsync(
            id,
            itemId,
            request,
            currentUserId,
            canManageOthers,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:int}/post")]
    [Authorize(Policy = "StockReconciliations.Post")]
    [ProducesResponseType(
        typeof(StockReconciliationResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockReconciliationResponseDto>> Post(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        bool canManageOthers = CanManageOthers();

        var result = await _stockReconciliationService.PostAsync(
            id,
            currentUserId,
            canManageOthers,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = "StockReconciliations.CancelDraft")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        bool canManageOthers = CanManageOthers();

        await _stockReconciliationService.CancelAsync(
            id,
            currentUserId,
            canManageOthers,
            cancellationToken);

        return NoContent();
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

    private bool CanManageOthers()
    {
        return User.IsInRole("MANAGER") ||
               User.IsInRole("ADMIN");
    }
}
