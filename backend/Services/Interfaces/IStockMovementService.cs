using backend.DTOs.StockMovements;

namespace backend.Services.Interfaces;

public interface IStockMovementService
{
    Task<StockMovementResponseDto> GetByIdAsync(
        int id,
        int currentUserId,
        bool canViewAllDrafts,
        CancellationToken cancellationToken = default);

    Task<StockMovementListResponseDto> GetAllAsync(
        StockMovementQueryDto query,
        int currentUserId,
        bool canViewAllDrafts,
        CancellationToken cancellationToken = default);

    Task<StockMovementResponseDto> CreateDraftAsync(
        StockMovementDraftRequestDto request,
        int createdByUserId,
        CancellationToken cancellationToken = default);

    Task<StockMovementResponseDto> UpdateDraftAsync(
        int id,
        StockMovementDraftRequestDto request,
        int currentUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default);

    Task<StockMovementResponseDto> PostAsync(
        int id,
        int postedByUserId,
        CancellationToken cancellationToken = default);

    Task<StockMovementResponseDto> DispatchAsync(
    int id,
    DispatchStockMovementRequestDto request,
    CancellationToken cancellationToken = default);

    Task<StockMovementResponseDto> ReceiveAsync(
    int id,
    ReceiveStockMovementRequestDto request,
    int currentUserId,
    CancellationToken cancellationToken = default);


    Task CancelAsync(
        int id,
        int currentUserId,
        bool canManageOthers,
        CancellationToken cancellationToken = default);

    Task<StockMovementResponseDto> ReverseAsync(
        int id,
        ReverseStockMovementRequestDto request,
        int reversedByUserId,
        CancellationToken cancellationToken = default);
}