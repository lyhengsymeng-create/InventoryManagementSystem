using backend.DTOs.Branches;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/branches")]
[Authorize]
public sealed class BranchesController : ControllerBase
{
    private readonly IBranchService _branchService;

    public BranchesController(IBranchService branchService)
    {
        _branchService = branchService;
    }

    // ADMIN, MANAGER and STAFF can read branches.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BranchResponseDto>>>
        GetAll(CancellationToken cancellationToken)
    {
        var branches = await _branchService.GetAllAsync(
            cancellationToken);

        return Ok(branches);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BranchResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var branch = await _branchService.GetByIdAsync(
            id,
            cancellationToken);
        return Ok(branch);
    }

    // Only ADMIN and MANAGER can create.
    [HttpPost]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<ActionResult<BranchResponseDto>> Create(
        [FromBody] CreateBranchRequestDto request,
        CancellationToken cancellationToken)
    {
       
       
            var branch = await _branchService.CreateAsync(
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = branch.Id },
                branch);
        
    }

    // Only ADMIN and MANAGER can update.
    [HttpPut("{id:int}")]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<ActionResult<BranchResponseDto>> Update(
        int id,
        [FromBody] UpdateBranchRequestDto request,
        CancellationToken cancellationToken)
    {
       
            var branch = await _branchService.UpdateAsync(
                id,
                request,
                cancellationToken);
            return Ok(branch);
    }
        
       
    

    // Only ADMIN and MANAGER can deactivate.
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {

        await _branchService.DeactivateAsync(
          id,
          cancellationToken);

        return NoContent();
    }
       
   
}