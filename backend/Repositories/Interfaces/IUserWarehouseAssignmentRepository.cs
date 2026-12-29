using backend.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories.Interfaces;

public interface IUserWarehouseAssignmentRepository
{
    Task<IReadOnlyList<UserWarehouseAssignment>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<UserWarehouseAssignment?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<User?> GetUserByIdAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<Warehouse?> GetWarehouseByIdAsync(
        int warehouseId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> GetActiveUserBranchIdsAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> GetActiveWarehouseBranchIdsAsync(
        int warehouseId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsActiveAssignmentAsync(
        int userId,
        int warehouseId,
        CancellationToken cancellationToken = default);

    Task<bool> LockUserForUpdateAsync(
        int userId,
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
        UserWarehouseAssignment assignment,
        CancellationToken cancellationToken = default);

    Task ReloadAsync(
        UserWarehouseAssignment assignment,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
