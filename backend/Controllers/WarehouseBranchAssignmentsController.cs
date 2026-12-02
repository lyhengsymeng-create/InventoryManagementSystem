
using backend.DTOs.WarehouseBranchAssignments;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/warehouse-branch-assignments")]
[Authorize]
public sealed class WarehouseBranchAssignmentsController : ControllerBase
{
    private readonly IWarehouseBranchAssignmentService _assignmentService;

    public WarehouseBranchAssignmentsController(
        IWarehouseBranchAssignmentService assignmentService)
    {
        _assignmentService = assignmentService;
    }

    // ADMIN, MANAGER and STAFF can read assignments.
    [HttpGet]
    public async Task<
        ActionResult<IReadOnlyList<WarehouseBranchAssignmentResponseDto>>>
        GetAll(CancellationToken cancellationToken)
    {
        var assignments = await _assignmentService.GetAllAsync(
            cancellationToken);

        return Ok(assignments);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WarehouseBranchAssignmentResponseDto>>
        GetById(
            int id,
            CancellationToken cancellationToken)
    {
        var assignment = await _assignmentService.GetByIdAsync(
            id,
            cancellationToken);

        return Ok(assignment);
    }

    // Only ADMIN and MANAGER can create assignments.
    [HttpPost]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<ActionResult<WarehouseBranchAssignmentResponseDto>>
        Create(
            [FromBody] CreateWarehouseBranchAssignmentRequestDto request,
            CancellationToken cancellationToken)
    {
        var assignment = await _assignmentService.CreateAsync(
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = assignment.Id },
            assignment);
    }

    // Only ADMIN and MANAGER can deactivate assignments.
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        await _assignmentService.DeactivateAsync(
            id,
            cancellationToken);

        return NoContent();
    }
}
