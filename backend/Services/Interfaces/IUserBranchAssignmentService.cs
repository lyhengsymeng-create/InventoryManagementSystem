using backend.DTOs.UserBranchAssignments;

namespace backend.Services.Interfaces;

public interface IUserBranchAssignmentService
{
    Task<IReadOnlyList<UserBranchAssignmentResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<UserBranchAssignmentResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<UserBranchAssignmentResponseDto> CreateAsync(
        CreateUserBranchAssignmentRequestDto request,
        int assignedByUserId,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        int id,
        int deactivatedByUserId,
        CancellationToken cancellationToken = default);
}