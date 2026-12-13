namespace backend.Services.Interfaces;

public interface IStockMovementReferenceNumberGenerator
{
    Task<string> GenerateAsync(
        CancellationToken cancellationToken = default);
}