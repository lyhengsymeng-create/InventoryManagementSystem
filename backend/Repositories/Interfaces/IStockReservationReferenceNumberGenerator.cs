namespace backend.Services.Interfaces;

public interface IStockReservationReferenceNumberGenerator
{
    Task<string> GenerateAsync(
        CancellationToken cancellationToken = default);
}