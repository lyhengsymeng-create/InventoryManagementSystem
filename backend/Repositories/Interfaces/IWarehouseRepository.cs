
using backend.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories.Interfaces;

public interface IWarehouseRepository
{
    Task<IReadOnlyList<Warehouse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<Warehouse?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(
        string normalizedCode,
        int? excludeWarehouseId = null,
        CancellationToken cancellationToken = default);

    Task<Branch?> GetBranchByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveDependenciesAsync(
        int warehouseId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Warehouse warehouse,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<bool> LockBranchForUpdateAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<bool> LockWarehouseForUpdateAsync(
        int warehouseId,
        CancellationToken cancellationToken = default);

    Task ReloadAsync(
        Warehouse warehouse,
        CancellationToken cancellationToken = default);
}
