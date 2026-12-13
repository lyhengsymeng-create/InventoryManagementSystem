
using backend.DTOs.StockReconciliations;

namespace backend.Services.Interfaces;

public interface IStockReconciliationService
{
    Task<StockReconciliationResponseDto> CreateDraftAsync(
        CreateStockReconciliationRequestDto request,
        int createdByUserId,
        CancellationToken cancellationToken = default);

    Task<StockReconciliationResponseDto> GetByIdAsync(
        int id,
        int currentUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default);

    Task<StockReconciliationResponseDto> UpdateCountAsync(
        int id,
        int itemId,
        UpdateStockReconciliationCountRequestDto request,
        int currentUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default);

    Task<StockReconciliationResponseDto> PostAsync(
        int id,
        int postedByUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default);

    Task CancelAsync(
        int id,
        int currentUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default);
}
