using backend.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories.Interfaces;

public interface IBranchRepository
{
    Task<IReadOnlyList<Branch>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<Branch?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(
        string normalizedCode,
        int? excludeBranchId = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveDependenciesAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Branch branch,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(
    CancellationToken cancellationToken = default);

    Task<bool> LockBranchForUpdateAsync(
        int branchId,
        CancellationToken cancellationToken = default);
}