using backend.Data;
using backend.Models;
using backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories;

public sealed class StockReservationRepository
    : IStockReservationRepository
{
    private readonly AppDbContext _dbContext;

    public StockReservationRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        _dbContext = dbContext;
    }

    public async Task<Product?> GetProductByIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(
                product => product.Id == productId,
                cancellationToken);
    }

    public async Task<WarehouseLocation?> GetWarehouseLocationByIdAsync(
        int locationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.WarehouseLocations
            .AsNoTracking()
            .Include(location => location.Warehouse)
            .FirstOrDefaultAsync(
                location => location.Id == locationId,
                cancellationToken);
    }

    public async Task<InventoryBalance?> LockInventoryBalanceForUpdateAsync(
        int productId,
        int warehouseLocationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.InventoryBalances
            .FromSqlInterpolated($"""
                SELECT *
                FROM "InventoryBalances"
                WHERE "ProductId" = {productId}
                  AND "WarehouseLocationId" = {warehouseLocationId}
                FOR UPDATE
                """)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<StockReservation?> GetByIdAsync(
        int reservationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockReservations
            .AsNoTracking()
            .AsSplitQuery()
            .Include(reservation => reservation.Product)
            .Include(reservation => reservation.WarehouseLocation)
                .ThenInclude(location => location.Warehouse)
            .Include(reservation => reservation.CreatedByUser)
            .FirstOrDefaultAsync(
                reservation => reservation.Id == reservationId,
                cancellationToken);
    }

    public async Task<StockReservation?> LockReservationForUpdateAsync(
        int reservationId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockReservations
            .FromSqlInterpolated($"""
                SELECT *
                FROM "StockReservations"
                WHERE "Id" = {reservationId}
                FOR UPDATE
                """)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(
        StockReservation reservation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reservation);

        await _dbContext.StockReservations.AddAsync(
            reservation,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Database.BeginTransactionAsync(
            cancellationToken);
    }

    public async Task<long> GetNextReferenceSequenceValueAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Database
            .SqlQueryRaw<long>(
                """SELECT nextval('"StockReservationReferenceSequence"') AS "Value" """)
            .SingleAsync(cancellationToken);
    }
}