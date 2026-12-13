using System.Security.Claims;
using backend.DTOs.StockMovements;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/stock-movements")]
[Authorize]
public class StockMovementsController : ControllerBase
{
    private readonly IStockMovementService _stockMovementService;

    public StockMovementsController(
        IStockMovementService stockMovementService)
    {
        ArgumentNullException.ThrowIfNull(stockMovementService);

        _stockMovementService = stockMovementService;
    }

    [HttpGet]
    [Authorize(Policy = "StockMovements.Read")]
    [ProducesResponseType(
        typeof(StockMovementListResponseDto),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<StockMovementListResponseDto>> GetAll(
        [FromQuery] StockMovementQueryDto query,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        bool canViewAllDrafts = CanManageOthers();

        var result = await _stockMovementService.GetAllAsync(
            query,
            currentUserId,
            canViewAllDrafts,
            cancellationToken);

        return Ok(result);
    }



    [HttpGet("{id:int}")]
    [Authorize(Policy = "StockMovements.Read")]
    [ProducesResponseType(
        typeof(StockMovementResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockMovementResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        bool canViewAllDrafts = CanManageOthers();

        var result = await _stockMovementService.GetByIdAsync(
            id,
            currentUserId,
            canViewAllDrafts,
            cancellationToken);

        return Ok(result);
    }


    [HttpPost]
    [Authorize(Policy = "StockMovements.CreateDraft")]
    [ProducesResponseType(
        typeof(StockMovementResponseDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StockMovementResponseDto>> CreateDraft(
        [FromBody] StockMovementDraftRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int userId))
        {
            return Forbid();
        }

        var result = await _stockMovementService.CreateDraftAsync(
            request,
            userId,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }



    [HttpPut("{id:int}")]
    [Authorize(Policy = "StockMovements.UpdateDraft")]
    [ProducesResponseType(
        typeof(StockMovementResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockMovementResponseDto>> UpdateDraft(
        int id,
        [FromBody] StockMovementDraftRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Forbid();
        }

        bool canManageOthers = CanManageOthers();

        var result = await _stockMovementService.UpdateDraftAsync(
            id,
            request,
            currentUserId,
            canManageOthers,
            cancellationToken);

        return Ok(result);
    }


    [HttpPost("{id:int}/post")]
    [Authorize(Policy = "StockMovements.Post")]
    [ProducesResponseType(
        typeof(StockMovementResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockMovementResponseDto>> Post(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int userId))
        {
            return Forbid();
        }

        var result = await _stockMovementService.PostAsync(
            id,
            userId,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:int}/dispatch")]
    [Authorize(Policy = "StockMovements.Post")]
    [ProducesResponseType(
    typeof(StockMovementResponseDto),
    StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockMovementResponseDto>> Dispatch(
    int id,
    [FromBody] DispatchStockMovementRequestDto request,
    CancellationToken cancellationToken)
    {
        var result = await _stockMovementService.DispatchAsync(
            id,
            request,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:int}/receive")]
    [Authorize(Policy = "StockMovements.Post")]
    [ProducesResponseType(typeof(StockMovementResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockMovementResponseDto>> Receive(
    int id,
    [FromBody] ReceiveStockMovementRequestDto request,
    CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
        {
            return Unauthorized();
        }

        var result = await _stockMovementService.ReceiveAsync(
            id,
            request,
            currentUserId,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = "StockMovements.CancelDraft")]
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

        await _stockMovementService.CancelAsync(
            id,
            currentUserId,
            canManageOthers,
            cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:int}/reverse")]
    [Authorize(Policy = "StockMovements.Reverse")]
    [ProducesResponseType(
        typeof(StockMovementResponseDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockMovementResponseDto>> Reverse(
        int id,
        [FromBody] ReverseStockMovementRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out int userId))
        {
            return Forbid();
        }

        var result = await _stockMovementService.ReverseAsync(
            id,
            request,
            userId,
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

    private bool CanManageOthers()
    {
        return User.IsInRole("MANAGER") ||
               User.IsInRole("ADMIN");
    }
}
