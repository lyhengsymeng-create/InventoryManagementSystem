using backend.Data;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace backend.Repositories;

public sealed class BranchRepository : IBranchRepository
{
    private readonly AppDbContext _dbContext;

    public BranchRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Branch>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Branches
            .AsNoTracking()
            .OrderBy(b => b.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<Branch?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Branches
            .FirstOrDefaultAsync(
                b => b.Id == id,
                cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string normalizedCode,
        int? excludeBranchId = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Branches
            .AnyAsync(
                b => b.Code == normalizedCode &&
                     (!excludeBranchId.HasValue ||
                      b.Id != excludeBranchId.Value),
                cancellationToken);
    }

    public async Task<bool> HasActiveDependenciesAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        var ownsActiveWarehouse = await _dbContext.Warehouses
            .AnyAsync(
                w => w.OwnerBranchId == branchId && w.IsActive,
                cancellationToken);

        if (ownsActiveWarehouse)
        {
            return true;
        }

        return await _dbContext.WarehouseBranchAssignments
            .AnyAsync(
                a => a.BranchId == branchId && a.IsActive,
                cancellationToken);
    }

    public async Task AddAsync(
        Branch branch,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Branches.AddAsync(
            branch,
            cancellationToken);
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
                ConstraintName: "UX_Branches_Code"
            })
        {
            throw new BranchCodeAlreadyExistsException();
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

    public async Task<IDbContextTransaction> BeginTransactionAsync(
    CancellationToken cancellationToken = default)
    {
        return await _dbContext.Database.BeginTransactionAsync(
            cancellationToken);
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
        return lockedIds.Count  > 0;
    }
}