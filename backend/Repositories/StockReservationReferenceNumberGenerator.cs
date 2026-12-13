using System.Globalization;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class StockReservationReferenceNumberGenerator
    : IStockReservationReferenceNumberGenerator
{
    private readonly IStockReservationRepository _repository;

    public StockReservationReferenceNumberGenerator(
        IStockReservationRepository repository)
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

        return $"RS-{yearMonth}-{sequenceNumber.ToString("D6", CultureInfo.InvariantCulture)}";
    }
}