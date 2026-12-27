using System.Security.Claims;
using backend.DTOs.UserBranchAssignments;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/user-branch-assignments")]
[Authorize(Roles = "ADMIN")]
public sealed class UserBranchAssignmentsController : ControllerBase
{
    private readonly IUserBranchAssignmentService _service;

    public UserBranchAssignmentsController(IUserBranchAssignmentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserBranchAssignmentResponseDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetAllAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserBranchAssignmentResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<UserBranchAssignmentResponseDto>> Create(
        [FromBody] CreateUserBranchAssignmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        if (actorId is null)
            return Unauthorized();

        var result = await _service.CreateAsync(request, actorId.Value, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        if (actorId is null)
            return Unauthorized();

        await _service.DeactivateAsync(id, actorId.Value, cancellationToken);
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