
using backend.DTOs.Branches;

namespace backend.Services.Interfaces;

public interface IBranchService
{
    Task<IReadOnlyList<BranchResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<BranchResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<BranchResponseDto> CreateAsync(
        CreateBranchRequestDto request,
        CancellationToken cancellationToken = default);

    Task<BranchResponseDto> UpdateAsync(
        int id,
        UpdateBranchRequestDto request,
        CancellationToken cancellationToken = default);

    Task  DeactivateAsync(
        int id,
        CancellationToken cancellationToken = default);
}
