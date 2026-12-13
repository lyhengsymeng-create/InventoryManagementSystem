using backend.Models;

namespace backend.DTOs.StockReservations;

public class StockReservationResponseDto
{
    public int Id { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public int ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string ProductSku { get; init; } = string.Empty;

    public int WarehouseId { get; init; }

    public string WarehouseName { get; init; } = string.Empty;

    public int WarehouseLocationId { get; init; }

    public string WarehouseLocationCode { get; init; } = string.Empty;

    public decimal Quantity { get; init; }

    public decimal ReleasedQuantity { get; init; }

    public decimal RemainingQuantity { get; init; }

    public StockReservationStatus Status { get; init; }

    public string? Reason { get; init; }

    public string? Notes { get; init; }

    public int CreatedByUserId { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }
}