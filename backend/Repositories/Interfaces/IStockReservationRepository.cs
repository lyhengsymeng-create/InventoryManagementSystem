using backend.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace backend.Repositories.Interfaces;

public interface IStockReservationRepository
{
    Task<Product?> GetProductByIdAsync(
        int productId,
        CancellationToken cancellationToken = default);

    Task<WarehouseLocation?> GetWarehouseLocationByIdAsync(
        int locationId,
        CancellationToken cancellationToken = default);

    Task<InventoryBalance?> LockInventoryBalanceForUpdateAsync(
        int productId,
        int warehouseLocationId,
        CancellationToken cancellationToken = default);

    Task<StockReservation?> GetByIdAsync(
        int reservationId,
        CancellationToken cancellationToken = default);

    Task<StockReservation?> LockReservationForUpdateAsync(
        int reservationId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        StockReservation reservation,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<long> GetNextReferenceSequenceValueAsync(
        CancellationToken cancellationToken = default);
}