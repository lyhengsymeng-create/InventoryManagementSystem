
using backend.Data;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace backend.Repositories;

public sealed class WarehouseBranchAssignmentRepository
    : IWarehouseBranchAssignmentRepository
{
    private const string ActiveAssignmentUniqueConstraint =
        "UX_WarehouseBranchAssignments_Active";

    private readonly AppDbContext _dbContext;

    public WarehouseBranchAssignmentRepository(
        AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<WarehouseBranchAssignment>>
        GetAllAsync(
            CancellationToken cancellationToken = default)
    {
        return await _dbContext.WarehouseBranchAssignments
            .AsNoTracking()
            .Include(a => a.Warehouse)
            .Include(a => a.Branch)
            .OrderBy(a => a.Warehouse.Code)
            .ThenBy(a => a.Branch.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<WarehouseBranchAssignment?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.WarehouseBranchAssignments
            .Include(a => a.Warehouse)
            .Include(a => a.Branch)
            .FirstOrDefaultAsync(
                a => a.Id == id,
                cancellationToken);
    }

    public async Task<Branch?> GetBranchByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Branches
            .FirstOrDefaultAsync(
                b => b.Id == branchId,
                cancellationToken);
    }

    public async Task<Warehouse?> GetWarehouseByIdAsync(
        int warehouseId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Warehouses
            .FirstOrDefaultAsync(
                w => w.Id == warehouseId,
                cancellationToken);
    }

    public async Task<bool> ExistsActiveAssignmentAsync(
        int warehouseId,
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.WarehouseBranchAssignments
            .AnyAsync(
                a => a.WarehouseId == warehouseId
                     && a.BranchId == branchId
                     && a.IsActive,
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

    public async Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Database.BeginTransactionAsync(
            cancellationToken);
    }

    public async Task AddAsync(
        WarehouseBranchAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        await _dbContext.WarehouseBranchAssignments.AddAsync(
            assignment,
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
                ConstraintName: ActiveAssignmentUniqueConstraint
            })
        {
            throw new WarehouseBranchAssignmentAlreadyExistsException();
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

    public async Task ReloadAsync(
    WarehouseBranchAssignment assignment,
    CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        await _dbContext.Entry(assignment)
            .ReloadAsync(cancellationToken);
    }
}
