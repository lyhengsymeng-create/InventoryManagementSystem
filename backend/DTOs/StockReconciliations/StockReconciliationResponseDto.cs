
using backend.Models;

namespace backend.DTOs.StockReconciliations;

public class StockReconciliationResponseDto
{
    public int Id { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public StockReconciliationStatus Status { get; init; }

    public int WarehouseLocationId { get; init; }

    public string WarehouseLocationCode { get; init; } = string.Empty;

    public string WarehouseLocationName { get; init; } = string.Empty;

    public string LocationType { get; init; } = string.Empty;

    public int WarehouseId { get; init; }

    public string WarehouseName { get; init; } = string.Empty;

    public string? Reason { get; init; }

    public string? Notes { get; init; }

    public int CreatedByUserId { get; init; }

    public string CreatedByUserName { get; init; } = string.Empty;

    public int? PostedByUserId { get; init; }

    public string? PostedByUserName { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }

    public DateTime? PostedAtUtc { get; init; }

    public int ItemCount { get; init; }

    public int CountedItemCount { get; init; }

    public decimal TotalPositiveVariance { get; init; }

    public decimal TotalNegativeVariance { get; init; }

    public List<StockReconciliationItemResponseDto> Items { get; init; }
        = new();
}
