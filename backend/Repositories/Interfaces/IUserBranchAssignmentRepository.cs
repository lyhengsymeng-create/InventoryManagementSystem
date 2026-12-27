using backend.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories.Interfaces;

public interface IUserBranchAssignmentRepository
{
    Task<IReadOnlyList<UserBranchAssignment>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<UserBranchAssignment?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<User?> GetUserByIdAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<Branch?> GetBranchByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsActiveAssignmentAsync(
        int userId,
        int branchId,
        CancellationToken cancellationToken = default);

    Task<bool> LockUserForUpdateAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<bool> LockBranchForUpdateAsync(
        int branchId,
        CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task AddAsync(
        UserBranchAssignment assignment,
        CancellationToken cancellationToken = default);

    Task ReloadAsync(
        UserBranchAssignment assignment,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
}