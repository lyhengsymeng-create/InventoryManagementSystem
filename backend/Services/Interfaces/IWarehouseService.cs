
using backend.DTOs.Warehouses;

namespace backend.Services.Interfaces;

public interface IWarehouseService
{
    Task<IReadOnlyList<WarehouseResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<WarehouseResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<WarehouseResponseDto> CreateAsync(
        CreateWarehouseRequestDto request,
        CancellationToken cancellationToken = default);

    Task<WarehouseResponseDto> UpdateAsync(
        int id,
        UpdateWarehouseRequestDto request,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        int id,
        CancellationToken cancellationToken = default);
}
