using backend.DTOs.UserBranchAssignments;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class UserBranchAssignmentService : IUserBranchAssignmentService
{
    private readonly IUserBranchAssignmentRepository _repository;

    public UserBranchAssignmentService(
        IUserBranchAssignmentRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<UserBranchAssignmentResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await _repository.GetAllAsync(cancellationToken);
        return rows.Select(Map).ToList();
    }

    public async Task<UserBranchAssignmentResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new ArgumentException("Assignment ID must be greater than zero.", nameof(id));

        var row = await _repository.GetByIdAsync(id, cancellationToken);
        if (row is null)
            throw new UserBranchAssignmentNotFoundException(id);

        return Map(row);
    }

    public async Task<UserBranchAssignmentResponseDto> CreateAsync(
        CreateUserBranchAssignmentRequestDto request,
        int assignedByUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.UserId <= 0)
            throw new ArgumentException("User ID must be greater than zero.", nameof(request.UserId));
        if (request.BranchId <= 0)
            throw new ArgumentException("Branch ID must be greater than zero.", nameof(request.BranchId));
        if (assignedByUserId <= 0)
            throw new ArgumentException("Authenticated actor ID is invalid.", nameof(assignedByUserId));

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        // Keep a deterministic lock order: User -> Branch.
        if (!await _repository.LockUserForUpdateAsync(request.UserId, cancellationToken))
            throw new UserNotFoundException(request.UserId);

        if (!await _repository.LockBranchForUpdateAsync(request.BranchId, cancellationToken))
            throw new BranchNotFoundException(request.BranchId);

        var user = await _repository.GetUserByIdAsync(request.UserId, cancellationToken);
        if (user is null)
            throw new UserNotFoundException(request.UserId);
        if (!user.IsActive)
            throw new InactiveUserCannotBeAssignedException();

        var branch = await _repository.GetBranchByIdAsync(request.BranchId, cancellationToken);
        if (branch is null)
            throw new BranchNotFoundException(request.BranchId);
        if (!branch.IsActive)
            throw new InactiveBranchCannotBeAssignedException();

        if (await _repository.ExistsActiveAssignmentAsync(
            request.UserId, request.BranchId, cancellationToken))
            throw new UserBranchAssignmentAlreadyExistsException();

        var assignment = new UserBranchAssignment
        {
            UserId = user.Id,
            BranchId = branch.Id,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            AssignedByUserId = assignedByUserId,
            DeactivatedAtUtc = null,
            DeactivatedByUserId = null
        };

        await _repository.AddAsync(assignment, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(assignment);
    }

    public async Task DeactivateAsync(
        int id,
        int deactivatedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new ArgumentException("Assignment ID must be greater than zero.", nameof(id));
        if (deactivatedByUserId <= 0)
            throw new ArgumentException("Authenticated actor ID is invalid.", nameof(deactivatedByUserId));

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        var assignment = await _repository.GetByIdAsync(id, cancellationToken);
        if (assignment is null)
            throw new UserBranchAssignmentNotFoundException(id);

        // Use the same parent lock order as CreateAsync.
        if (!await _repository.LockUserForUpdateAsync(assignment.UserId, cancellationToken))
            throw new UserNotFoundException(assignment.UserId);
        if (!await _repository.LockBranchForUpdateAsync(assignment.BranchId, cancellationToken))
            throw new BranchNotFoundException(assignment.BranchId);

        await _repository.ReloadAsync(assignment, cancellationToken);

        // Idempotent: preserve the original deactivation audit values.
        if (!assignment.IsActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        assignment.IsActive = false;
        assignment.DeactivatedAtUtc = DateTime.UtcNow;
        assignment.DeactivatedByUserId = deactivatedByUserId;

        await _repository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static UserBranchAssignmentResponseDto Map(UserBranchAssignment row)
    {
        return new UserBranchAssignmentResponseDto
        {
            Id = row.Id,
            UserId = row.UserId,
            BranchId = row.BranchId,
            IsActive = row.IsActive,
            CreatedAtUtc = row.CreatedAtUtc,
            AssignedByUserId = row.AssignedByUserId,
            DeactivatedAtUtc = row.DeactivatedAtUtc,
            DeactivatedByUserId = row.DeactivatedByUserId
        };
    }
}