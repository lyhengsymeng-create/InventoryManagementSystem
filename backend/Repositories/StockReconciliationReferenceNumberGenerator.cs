
using backend.Repositories.Interfaces;

namespace backend.Repositories;

public sealed class StockReconciliationReferenceNumberGenerator
    : IStockReconciliationReferenceNumberGenerator
{
    private readonly IStockReconciliationRepository _repository;

    public StockReconciliationReferenceNumberGenerator(
        IStockReconciliationRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);

        _repository = repository;
    }

    public async Task<string> GenerateAsync(
        CancellationToken cancellationToken = default)
    {
        var sequenceValue =
            await _repository.GetNextReferenceSequenceValueAsync(
                cancellationToken);

        var yearMonth = DateTime.UtcNow.ToString("yyyyMM");

        return $"RC-{yearMonth}-{sequenceValue:D6}";
    }
}
