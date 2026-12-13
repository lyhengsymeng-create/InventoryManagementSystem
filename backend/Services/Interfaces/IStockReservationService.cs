using backend.DTOs.StockReservations;

namespace backend.Services.Interfaces;

public interface IStockReservationService
{
    Task<StockReservationResponseDto> CreateAsync(
        StockReservationCreateRequestDto request,
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<StockReservationResponseDto> GetByIdAsync(
        int reservationId,
        CancellationToken cancellationToken = default);

    Task<StockReservationResponseDto> ReleaseAsync(
        int reservationId,
        StockReservationReleaseRequestDto request,
        CancellationToken cancellationToken = default);
}