
namespace backend.Repositories.Interfaces;

public interface IStockReconciliationReferenceNumberGenerator
{
    Task<string> GenerateAsync(
        CancellationToken cancellationToken = default);
}
