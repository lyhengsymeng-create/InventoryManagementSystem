using System.Globalization;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public class StockMovementReferenceNumberGenerator
    : IStockMovementReferenceNumberGenerator
{
    private readonly IStockMovementRepository _repository;

    public StockMovementReferenceNumberGenerator(
        IStockMovementRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        _repository = repository;
    }

    public async Task<string> GenerateAsync(
        CancellationToken cancellationToken = default)
    {
        var sequenceNumber = await _repository
            .GetNextReferenceSequenceValueAsync(cancellationToken);

        var yearMonth = DateTime.UtcNow.ToString(
            "yyyyMM",
            CultureInfo.InvariantCulture);

        return $"SM-{yearMonth}-{sequenceNumber.ToString("D6", CultureInfo.InvariantCulture)}";
    }
}