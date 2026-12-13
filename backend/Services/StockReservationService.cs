using backend.DTOs.StockReservations;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class StockReservationService : IStockReservationService
{
    private readonly IStockReservationRepository _repository;
    private readonly IStockReservationReferenceNumberGenerator _referenceGenerator;

    public StockReservationService(
        IStockReservationRepository repository,
        IStockReservationReferenceNumberGenerator referenceGenerator)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(referenceGenerator);

        _repository = repository;
        _referenceGenerator = referenceGenerator;
    }

    public async Task<StockReservationResponseDto> CreateAsync(
        StockReservationCreateRequestDto request,
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (currentUserId <= 0)
        {
            throw new ArgumentException(
                "Current user ID must be greater than zero.");
        }

        ValidateQuantity(request.Quantity);

        if (request.ProductId <= 0)
        {
            throw new ArgumentException("Invalid product ID.");
        }

        if (request.WarehouseLocationId <= 0)
        {
            throw new ArgumentException("Invalid warehouse location ID.");
        }

        var product = await _repository.GetProductByIdAsync(
            request.ProductId,
            cancellationToken);

        if (product is null)
        {
            throw new ProductNotFoundException(request.ProductId);
        }

        var location = await _repository.GetWarehouseLocationByIdAsync(
            request.WarehouseLocationId,
            cancellationToken);

        if (location is null)
        {
            throw new ArgumentException(
                $"Warehouse location {request.WarehouseLocationId} was not found.");
        }

        if (!location.IsActive)
        {
            throw new InvalidOperationException(
                "Cannot reserve stock from an inactive warehouse location.");
        }

        if (location.LocationType != WarehouseLocationTypes.SELLABLE)
        {
            throw new InvalidOperationException(
                "Stock can only be reserved from a SELLABLE location.");
        }

        if (!location.Warehouse.IsActive)
        {
            throw new InvalidOperationException(
                "Cannot reserve stock from an inactive warehouse.");
        }

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        // Lock the inventory balance before checking available stock.
        var balance = await _repository.LockInventoryBalanceForUpdateAsync(
            request.ProductId,
            request.WarehouseLocationId,
            cancellationToken);

        if (balance is null)
        {
            throw new InsufficientStockException(
                request.ProductId,
                request.WarehouseLocationId,
                0,
                request.Quantity);
        }

        var availableQuantity = balance.AvailableQuantity;

        if (request.Quantity > availableQuantity)
        {
            throw new InsufficientStockException(
                request.ProductId,
                request.WarehouseLocationId,
                availableQuantity,
                request.Quantity);
        }

        var referenceNumber = await _referenceGenerator.GenerateAsync(
            cancellationToken);

        var now = DateTime.UtcNow;

        var reservation = new StockReservation
        {
            ReferenceNumber = referenceNumber,
            ProductId = request.ProductId,
            WarehouseLocationId = request.WarehouseLocationId,
            Quantity = request.Quantity,
            ReleasedQuantity = 0,
            Status = StockReservationStatus.Active,
            Reason = NormalizeOptionalText(request.Reason),
            Notes = NormalizeOptionalText(request.Notes),
            CreatedByUserId = currentUserId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        // Reserve stock without reducing QuantityOnHand.
        balance.QuantityReserved += request.Quantity;
        balance.UpdatedAtUtc = now;

        await _repository.AddAsync(
            reservation,
            cancellationToken);

        await _repository.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetByIdAsync(
            reservation.Id,
            cancellationToken);
    }

    public async Task<StockReservationResponseDto> GetByIdAsync(
        int reservationId,
        CancellationToken cancellationToken = default)
    {
        if (reservationId <= 0)
        {
            throw new ArgumentException("Invalid reservation ID.");
        }

        var reservation = await _repository.GetByIdAsync(
            reservationId,
            cancellationToken);

        if (reservation is null)
        {
            throw new StockReservationNotFoundException(reservationId);
        }

        return MapToResponse(reservation);
    }

    public async Task<StockReservationResponseDto> ReleaseAsync(
        int reservationId,
        StockReservationReleaseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (reservationId <= 0)
        {
            throw new ArgumentException("Invalid reservation ID.");
        }

        ValidateQuantity(request.Quantity);

        await using var transaction =
            await _repository.BeginTransactionAsync(cancellationToken);

        // Lock reservation first.
        var reservation = await _repository.LockReservationForUpdateAsync(
            reservationId,
            cancellationToken);

        if (reservation is null)
        {
            throw new StockReservationNotFoundException(reservationId);
        }

        if (reservation.Status == StockReservationStatus.Released)
        {
            throw new InvalidOperationException(
                "This reservation has already been fully released.");
        }

        var remainingQuantity = reservation.RemainingQuantity;

        if (request.Quantity > remainingQuantity)
        {
            throw new InvalidOperationException(
                $"Cannot release {request.Quantity}. " +
                $"Remaining reserved quantity is {remainingQuantity}.");
        }

        // Lock the corresponding inventory balance.
        var balance = await _repository.LockInventoryBalanceForUpdateAsync(
            reservation.ProductId,
            reservation.WarehouseLocationId,
            cancellationToken);

        if (balance is null)
        {
            throw new InvalidOperationException(
                "Inventory balance was not found for this reservation.");
        }

        if (balance.QuantityReserved < request.Quantity)
        {
            throw new InvalidOperationException(
                "Reserved inventory quantity is inconsistent. " +
                "The release operation cannot continue.");
        }

        var now = DateTime.UtcNow;

        reservation.ReleasedQuantity += request.Quantity;
        reservation.UpdatedAtUtc = now;

        balance.QuantityReserved -= request.Quantity;
        balance.UpdatedAtUtc = now;

        reservation.Status =
            reservation.ReleasedQuantity == reservation.Quantity
                ? StockReservationStatus.Released
                : StockReservationStatus.PartiallyReleased;

        await _repository.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetByIdAsync(
            reservationId,
            cancellationToken);
    }

    private static void ValidateQuantity(decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException(
                "Quantity must be greater than zero.");
        }

        if (decimal.Round(quantity, 3) != quantity)
        {
            throw new ArgumentException(
                "Quantity supports a maximum of three decimal places.");
        }
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static StockReservationResponseDto MapToResponse(
        StockReservation reservation)
    {
        return new StockReservationResponseDto
        {
            Id = reservation.Id,
            ReferenceNumber = reservation.ReferenceNumber,

            ProductId = reservation.ProductId,
            ProductName = reservation.Product.Name,
            ProductSku = reservation.Product.SKU,

            WarehouseId = reservation.WarehouseLocation.WarehouseId,
            WarehouseName = reservation.WarehouseLocation.Warehouse.Name,

            WarehouseLocationId = reservation.WarehouseLocationId,
            WarehouseLocationCode = reservation.WarehouseLocation.Code,

            Quantity = reservation.Quantity,
            ReleasedQuantity = reservation.ReleasedQuantity,
            RemainingQuantity = reservation.RemainingQuantity,

            Status = reservation.Status,

            Reason = reservation.Reason,
            Notes = reservation.Notes,

            CreatedByUserId = reservation.CreatedByUserId,

            CreatedAtUtc = reservation.CreatedAtUtc,
            UpdatedAtUtc = reservation.UpdatedAtUtc
        };
    }
}