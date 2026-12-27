using backend.Data;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace backend.Repositories;

public sealed class UserBranchAssignmentRepository
    : IUserBranchAssignmentRepository
{
    private const string ActiveAssignmentUniqueConstraint =
        "UX_UserBranchAssignments_Active";

    private readonly AppDbContext _dbContext;

    public UserBranchAssignmentRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<UserBranchAssignment>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserBranchAssignments
            .AsNoTracking()
            .OrderBy(a => a.UserId)
            .ThenBy(a => a.BranchId)
            .ToListAsync(cancellationToken);
    }

    public Task<UserBranchAssignment?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.UserBranchAssignments
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public Task<User?> GetUserByIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public Task<Branch?> GetBranchByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == branchId, cancellationToken);
    }

    public Task<bool> ExistsActiveAssignmentAsync(
        int userId,
        int branchId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.UserBranchAssignments.AnyAsync(
            a => a.UserId == userId
                 && a.BranchId == branchId
                 && a.IsActive,
            cancellationToken);
    }

    public async Task<bool> LockUserForUpdateAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0) return false;

        var ids = await _dbContext.Database.SqlQuery<int>($"""
            SELECT "Id" AS "Value"
            FROM "Users"
            WHERE "Id" = {userId}
            FOR UPDATE
            """).ToListAsync(cancellationToken);

        return ids.Count > 0;
    }

    public async Task<bool> LockBranchForUpdateAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        if (branchId <= 0) return false;

        var ids = await _dbContext.Database.SqlQuery<int>($"""
            SELECT "Id" AS "Value"
            FROM "Branches"
            WHERE "Id" = {branchId}
            FOR UPDATE
            """).ToListAsync(cancellationToken);

        return ids.Count > 0;
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task AddAsync(
        UserBranchAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        await _dbContext.UserBranchAssignments.AddAsync(
            assignment, cancellationToken);
    }

    public async Task ReloadAsync(
        UserBranchAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        await _dbContext.Entry(assignment).ReloadAsync(cancellationToken);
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
            throw new UserBranchAssignmentAlreadyExistsException();
        }
    }

    private static PostgresException? FindPostgresException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException!)
        {
            if (current is PostgresException postgresException)
                return postgresException;

            if (current.InnerException is null)
                break;
        }

        return null;
    }
}