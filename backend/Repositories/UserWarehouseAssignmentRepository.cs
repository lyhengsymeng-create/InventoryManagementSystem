using backend.Data;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace backend.Repositories;

public sealed class UserWarehouseAssignmentRepository
    : IUserWarehouseAssignmentRepository
{
    private const string ActiveAssignmentUniqueConstraint =
        "UX_UserWarehouseAssignments_Active";

    private readonly AppDbContext _dbContext;

    public UserWarehouseAssignmentRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<UserWarehouseAssignment>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserWarehouseAssignments
            .AsNoTracking()
            .OrderBy(a => a.UserId)
            .ThenBy(a => a.WarehouseId)
            .ToListAsync(cancellationToken);
    }

    public Task<UserWarehouseAssignment?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.UserWarehouseAssignments
            .FirstOrDefaultAsync(
                a => a.Id == id,
                cancellationToken);
    }

    public Task<User?> GetUserByIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId,
                cancellationToken);
    }

    public Task<Warehouse?> GetWarehouseByIdAsync(
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Warehouses
            .FirstOrDefaultAsync(
                w => w.Id == warehouseId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<int>> GetActiveUserBranchIdsAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserBranchAssignments
            .Where(a => a.UserId == userId && a.IsActive)
            .Join(
                _dbContext.Branches.Where(b => b.IsActive),
                assignment => assignment.BranchId,
                branch => branch.Id,
                (assignment, branch) => assignment.BranchId)
            .Distinct()
            .OrderBy(branchId => branchId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<int>> GetActiveWarehouseBranchIdsAsync(
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.WarehouseBranchAssignments
            .Where(a => a.WarehouseId == warehouseId && a.IsActive)
            .Join(
                _dbContext.Branches.Where(b => b.IsActive),
                assignment => assignment.BranchId,
                branch => branch.Id,
                (assignment, branch) => assignment.BranchId)
            .Distinct()
            .OrderBy(branchId => branchId)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsActiveAssignmentAsync(
        int userId,
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.UserWarehouseAssignments.AnyAsync(
            a => a.UserId == userId
                 && a.WarehouseId == warehouseId
                 && a.IsActive,
            cancellationToken);
    }

    public async Task<bool> LockUserForUpdateAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            return false;
        }

        var lockedIds = await _dbContext.Database
            .SqlQuery<int>($"""
                SELECT "Id" AS "Value"
                FROM "Users"
                WHERE "Id" = {userId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        return lockedIds.Count > 0;
    }

    public async Task<bool> LockBranchForUpdateAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        if (branchId <= 0)
        {
            return false;
        }

        var lockedIds = await _dbContext.Database
            .SqlQuery<int>($"""
                SELECT "Id" AS "Value"
                FROM "Branches"
                WHERE "Id" = {branchId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        return lockedIds.Count > 0;
    }

    public async Task<bool> LockWarehouseForUpdateAsync(
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        if (warehouseId <= 0)
        {
            return false;
        }

        var lockedIds = await _dbContext.Database
            .SqlQuery<int>($"""
                SELECT "Id" AS "Value"
                FROM "Warehouses"
                WHERE "Id" = {warehouseId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        return lockedIds.Count > 0;
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Database.BeginTransactionAsync(
            cancellationToken);
    }

    public async Task AddAsync(
        UserWarehouseAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        await _dbContext.UserWarehouseAssignments.AddAsync(
            assignment,
            cancellationToken);
    }

    public async Task ReloadAsync(
        UserWarehouseAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        await _dbContext.Entry(assignment)
            .ReloadAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (FindPostgresException(ex) is
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: ActiveAssignmentUniqueConstraint
            })
        {
            throw new UserWarehouseAssignmentAlreadyExistsException();
        }
    }

    private static PostgresException? FindPostgresException(
        Exception exception)
    {
        for (var current = exception;
             current is not null;
             current = current.InnerException!)
        {
            if (current is PostgresException postgresException)
            {
                return postgresException;
            }

            if (current.InnerException is null)
            {
                break;
            }
        }

        return null;
    }
}
