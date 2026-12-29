using backend.DTOs.UserWarehouseAssignments;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class UserWarehouseAssignmentService
    : IUserWarehouseAssignmentService
{
    private readonly IUserWarehouseAssignmentRepository _repository;

    public UserWarehouseAssignmentService(
        IUserWarehouseAssignmentRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<UserWarehouseAssignmentResponseDto>>
        GetAllAsync(
            CancellationToken cancellationToken = default)
    {
        var assignments = await _repository.GetAllAsync(
            cancellationToken);

        return assignments
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<UserWarehouseAssignmentResponseDto> GetByIdAsync(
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
            throw new UserWarehouseAssignmentNotFoundException(id);
        }

        return MapToResponse(assignment);
    }

    public async Task<UserWarehouseAssignmentResponseDto> CreateAsync(
        CreateUserWarehouseAssignmentRequestDto request,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.UserId <= 0)
        {
            throw new ArgumentException(
                "User ID must be greater than zero.",
                nameof(request.UserId));
        }

        if (request.WarehouseId <= 0)
        {
            throw new ArgumentException(
                "Warehouse ID must be greater than zero.",
                nameof(request.WarehouseId));
        }

        if (actorUserId <= 0)
        {
            throw new ArgumentException(
                "Authenticated actor ID is invalid.",
                nameof(actorUserId));
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(
                cancellationToken);

        // Lock order: User -> Branches (ascending) -> Warehouse.
        var userLocked = await _repository.LockUserForUpdateAsync(
            request.UserId,
            cancellationToken);

        if (!userLocked)
        {
            throw new UserNotFoundException(request.UserId);
        }

        var user = await _repository.GetUserByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            throw new UserNotFoundException(request.UserId);
        }

        if (!user.IsActive)
        {
            throw new InactiveUserCannotBeAssignedException();
        }

        // Read candidate Branch IDs before locking them.
        // User Branch assignments are stable because the User row is locked.
        var userBranchIds =
            await _repository.GetActiveUserBranchIdsAsync(
                request.UserId,
                cancellationToken);

        // Read candidate Warehouse Branch IDs before locking Warehouse.
        var warehouseBranchIdsBeforeLock =
            await _repository.GetActiveWarehouseBranchIdsAsync(
                request.WarehouseId,
                cancellationToken);

        var branchIdsToLock = userBranchIds
            .Concat(warehouseBranchIdsBeforeLock)
            .Distinct()
            .OrderBy(branchId => branchId)
            .ToList();

        foreach (var branchId in branchIdsToLock)
        {
            var branchLocked =
                await _repository.LockBranchForUpdateAsync(
                    branchId,
                    cancellationToken);

            if (!branchLocked)
            {
                throw new BranchNotFoundException(branchId);
            }
        }

        // Warehouse is locked after all candidate Branch rows.
        var warehouseLocked =
            await _repository.LockWarehouseForUpdateAsync(
                request.WarehouseId,
                cancellationToken);

        if (!warehouseLocked)
        {
            throw new WarehouseNotFoundException(
                request.WarehouseId);
        }

        var warehouse = await _repository.GetWarehouseByIdAsync(
            request.WarehouseId,
            cancellationToken);

        if (warehouse is null)
        {
            throw new WarehouseNotFoundException(
                request.WarehouseId);
        }

        if (!warehouse.IsActive)
        {
            throw new InactiveWarehouseCannotBeAssignedException();
        }

        // Re-read both relationships after acquiring the locks.
        var currentUserBranchIds =
            await _repository.GetActiveUserBranchIdsAsync(
                request.UserId,
                cancellationToken);

        var currentWarehouseBranchIds =
            await _repository.GetActiveWarehouseBranchIdsAsync(
                request.WarehouseId,
                cancellationToken);

        var lockedBranchIds = branchIdsToLock.ToHashSet();

        // A newly active relationship was not part of our lock set.
        // Abort safely instead of validating against an unlocked Branch.
        var hasUnlockedBranch =
            currentUserBranchIds.Any(
                branchId => !lockedBranchIds.Contains(branchId))
            || currentWarehouseBranchIds.Any(
                branchId => !lockedBranchIds.Contains(branchId));

        if (hasUnlockedBranch)
        {
            throw new InvalidOperationException(
                "Branch assignments changed during this operation. Please retry.");
        }

        var hasCommonActiveBranch = currentUserBranchIds
            .Intersect(currentWarehouseBranchIds)
            .Any();

        if (!hasCommonActiveBranch)
        {
            throw new InvalidOperationException(
                "The user and warehouse must share at least one active branch.");
        }

        var alreadyExists =
            await _repository.ExistsActiveAssignmentAsync(
                request.UserId,
                request.WarehouseId,
                cancellationToken);

        if (alreadyExists)
        {
            throw new UserWarehouseAssignmentAlreadyExistsException();
        }

        var assignment = new UserWarehouseAssignment
        {
            UserId = user.Id,
            WarehouseId = warehouse.Id,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            AssignedByUserId = actorUserId,
            DeactivatedAtUtc = null,
            DeactivatedByUserId = null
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
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "Assignment ID must be greater than zero.",
                nameof(id));
        }

        if (actorUserId <= 0)
        {
            throw new ArgumentException(
                "Authenticated actor ID is invalid.",
                nameof(actorUserId));
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(
                cancellationToken);

        var assignment = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        if (assignment is null)
        {
            throw new UserWarehouseAssignmentNotFoundException(id);
        }

        // Use the same parent lock order as CreateAsync.
        // Locking User serializes changes to this user's assignments.
        var userLocked =
            await _repository.LockUserForUpdateAsync(
                assignment.UserId,
                cancellationToken);

        if (!userLocked)
        {
            throw new UserNotFoundException(assignment.UserId);
        }

        var warehouseLocked =
            await _repository.LockWarehouseForUpdateAsync(
                assignment.WarehouseId,
                cancellationToken);

        if (!warehouseLocked)
        {
            throw new WarehouseNotFoundException(
                assignment.WarehouseId);
        }

        // Refresh the assignment after acquiring its parent locks.
        await _repository.ReloadAsync(
            assignment,
            cancellationToken);

        // Idempotent: preserve the original deactivation audit values.
        if (!assignment.IsActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        assignment.IsActive = false;
        assignment.DeactivatedAtUtc = DateTime.UtcNow;
        assignment.DeactivatedByUserId = actorUserId;

        await _repository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static UserWarehouseAssignmentResponseDto MapToResponse(
        UserWarehouseAssignment assignment)
    {
        return new UserWarehouseAssignmentResponseDto
        {
            Id = assignment.Id,
            UserId = assignment.UserId,
            WarehouseId = assignment.WarehouseId,
            IsActive = assignment.IsActive,
            CreatedAtUtc = assignment.CreatedAtUtc,
            AssignedByUserId = assignment.AssignedByUserId,
            DeactivatedAtUtc = assignment.DeactivatedAtUtc,
            DeactivatedByUserId = assignment.DeactivatedByUserId
        };
    }
}