
using backend.DTOs.WarehouseBranchAssignments;

namespace backend.Services.Interfaces;

public interface IWarehouseBranchAssignmentService
{
    Task<IReadOnlyList<WarehouseBranchAssignmentResponseDto>>
        GetAllAsync(
            CancellationToken cancellationToken = default);

    Task<WarehouseBranchAssignmentResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<WarehouseBranchAssignmentResponseDto> CreateAsync(
        CreateWarehouseBranchAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        int id,
        CancellationToken cancellationToken = default);
}
