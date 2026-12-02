
using backend.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories.Interfaces;

public interface IWarehouseBranchAssignmentRepository
{
    Task<IReadOnlyList<WarehouseBranchAssignment>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<WarehouseBranchAssignment?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<Branch?> GetBranchByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<Warehouse?> GetWarehouseByIdAsync(
        int warehouseId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsActiveAssignmentAsync(
        int warehouseId,
        int branchId,
        CancellationToken cancellationToken = default);

    Task<bool> LockBranchForUpdateAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<bool> LockWarehouseForUpdateAsync(
        int warehouseId,
        CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task AddAsync(
        WarehouseBranchAssignment assignment,
        CancellationToken cancellationToken = default);

    Task ReloadAsync(
    WarehouseBranchAssignment assignment,
    CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
