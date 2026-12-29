
using System.Security.Claims;
using backend.DTOs.UserWarehouseAssignments;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/user-warehouse-assignments")]
[Authorize(Roles = "ADMIN")]
public sealed class UserWarehouseAssignmentsController : ControllerBase
{
    private readonly IUserWarehouseAssignmentService _service;

    public UserWarehouseAssignmentsController(
        IUserWarehouseAssignmentService service)
    {
        _service = service;
    }

    // GET: api/user-warehouse-assignments
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserWarehouseAssignmentResponseDto>>>
        GetAll(CancellationToken cancellationToken)
    {
        var assignments = await _service.GetAllAsync(
            cancellationToken);

        return Ok(assignments);
    }

    // GET: api/user-warehouse-assignments/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserWarehouseAssignmentResponseDto>>
        GetById(
            int id,
            CancellationToken cancellationToken)
    {
        var assignment = await _service.GetByIdAsync(
            id,
            cancellationToken);

        return Ok(assignment);
    }

    // POST: api/user-warehouse-assignments
    [HttpPost]
    public async Task<ActionResult<UserWarehouseAssignmentResponseDto>>
        Create([FromBody] CreateUserWarehouseAssignmentRequestDto request,
            CancellationToken cancellationToken)
    {
        var actorId = GetActorId();

        if (actorId is null)
        {
            return Unauthorized();
        }

        var assignment = await _service.CreateAsync(
            request,
            actorId.Value,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = assignment.Id },
            assignment);
    }

    // PATCH: api/user-warehouse-assignments/{id}/deactivate
    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();

        if (actorId is null)
        {
            return Unauthorized();
        }

        await _service.DeactivateAsync(
            id,
            actorId.Value,
            cancellationToken);

        return NoContent();
    }

    private int? GetActorId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return int.TryParse(value, out var userId) && userId > 0
            ? userId
            : null;
    }
}
