
using backend.DTOs.UserWarehouseAssignments;

namespace backend.Services.Interfaces;

public interface IUserWarehouseAssignmentService
{
    Task<IReadOnlyList<UserWarehouseAssignmentResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<UserWarehouseAssignmentResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<UserWarehouseAssignmentResponseDto> CreateAsync(
        CreateUserWarehouseAssignmentRequestDto request,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        int id,
        int actorUserId,
        CancellationToken cancellationToken = default);
}
