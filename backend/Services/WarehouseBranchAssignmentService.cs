
using backend.DTOs.WarehouseBranchAssignments;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class WarehouseBranchAssignmentService
    : IWarehouseBranchAssignmentService
{
    private readonly IWarehouseBranchAssignmentRepository
        _repository;

    public WarehouseBranchAssignmentService(
        IWarehouseBranchAssignmentRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<WarehouseBranchAssignmentResponseDto>>
        GetAllAsync(
            CancellationToken cancellationToken = default)
    {
        var assignments = await _repository.GetAllAsync(
            cancellationToken);

        return assignments
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<WarehouseBranchAssignmentResponseDto>
        GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "Assignment ID must be greater than zero.",
                nameof(id));
        }

        var assignment = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (assignment is null)
        {
            throw new WarehouseBranchAssignmentNotFoundException(id);
        }

        return MapToResponse(assignment);
    }

    public async Task<WarehouseBranchAssignmentResponseDto>
        CreateAsync(
            CreateWarehouseBranchAssignmentRequestDto request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.BranchId <= 0)
        {
            throw new ArgumentException(
                "Branch ID must be greater than zero.",
                nameof(request.BranchId));
        }

        if (request.WarehouseId <= 0)
        {
            throw new ArgumentException(
                "Warehouse ID must be greater than zero.",
                nameof(request.WarehouseId));
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(
                cancellationToken);

        // Always lock Branch first.
        var branchLocked = await _repository.LockBranchForUpdateAsync(
            request.BranchId,
            cancellationToken);

        if (!branchLocked)
        {
            throw new BranchNotFoundException(request.BranchId);
        }

        // Then lock Warehouse.
        var warehouseLocked =
            await _repository.LockWarehouseForUpdateAsync(
                request.WarehouseId,
                cancellationToken);

        if (!warehouseLocked)
        {
            throw new WarehouseNotFoundException(request.WarehouseId);
        }

        var branch = await _repository.GetBranchByIdAsync(
            request.BranchId,
            cancellationToken);

        if (branch is null)
        {
            throw new BranchNotFoundException(request.BranchId);
        }

        var warehouse = await _repository.GetWarehouseByIdAsync(
            request.WarehouseId,
            cancellationToken);

        if (warehouse is null)
        {
            throw new WarehouseNotFoundException(request.WarehouseId);
        }

        if (!branch.IsActive)
        {
            throw new InactiveBranchCannotBeAssignedException();
        }

        if (!warehouse.IsActive)
        {
            throw new InactiveWarehouseCannotBeAssignedException();
        }

        var alreadyExists =
            await _repository.ExistsActiveAssignmentAsync(
                request.WarehouseId,
                request.BranchId,
                cancellationToken);

        if (alreadyExists)
        {
            throw new WarehouseBranchAssignmentAlreadyExistsException();
        }

        var assignment = new WarehouseBranchAssignment
        {
            WarehouseId = warehouse.Id,
            BranchId = branch.Id,
            Warehouse = warehouse,
            Branch = branch,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            DeactivatedAtUtc = null
        };

        await _repository.AddAsync(
            assignment,
            cancellationToken);

        await _repository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToResponse(assignment);
    }

    public async Task DeactivateAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "Assignment ID must be greater than zero.",
                nameof(id));
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(
                cancellationToken);

        // Read assignment to discover the Branch and Warehouse IDs.
        var assignment = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (assignment is null)
        {
            throw new WarehouseBranchAssignmentNotFoundException(id);
        }

        var branchId = assignment.BranchId;
        var warehouseId = assignment.WarehouseId;

        // Keep the same lock order: Branch -> Warehouse.
        var branchLocked = await _repository.LockBranchForUpdateAsync(
            branchId,
            cancellationToken);

        if (!branchLocked)
        {
            throw new BranchNotFoundException(branchId);
        }

        var warehouseLocked =
            await _repository.LockWarehouseForUpdateAsync(
                warehouseId,
                cancellationToken);

        if (!warehouseLocked)
        {
            throw new WarehouseNotFoundException(warehouseId);
        }

        // Refresh tracked values after acquiring both locks.
        await _repository.ReloadAsync(
            assignment,
            cancellationToken);

        if (!assignment.IsActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        assignment.IsActive = false;
        assignment.DeactivatedAtUtc = DateTime.UtcNow;

        await _repository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static WarehouseBranchAssignmentResponseDto
        MapToResponse(WarehouseBranchAssignment assignment)
    {
        return new WarehouseBranchAssignmentResponseDto
        {
            Id = assignment.Id,
            WarehouseId = assignment.WarehouseId,
            WarehouseCode = assignment.Warehouse.Code,
            WarehouseName = assignment.Warehouse.Name,
            BranchId = assignment.BranchId,
            BranchCode = assignment.Branch.Code,
            BranchName = assignment.Branch.Name,
            IsActive = assignment.IsActive,
            CreatedAtUtc = assignment.CreatedAtUtc,
            DeactivatedAtUtc = assignment.DeactivatedAtUtc
        };
    }
}
