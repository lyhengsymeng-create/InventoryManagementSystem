
using backend.Models;

namespace backend.DTOs.StockMovements;

public class StockMovementListItemResponseDto
{
    public int Id { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public StockMovementType MovementType { get; init; }

    public StockMovementStatus Status { get; init; }

    public int? SourceWarehouseId { get; init; }

    public string? SourceWarehouseName { get; init; }

    public int? DestinationWarehouseId { get; init; }

    public string? DestinationWarehouseName { get; init; }

    public int ItemCount { get; init; }

    public int CreatedByUserId { get; init; }

    public string CreatedByUserName { get; init; } = string.Empty;

    public DateTime CreatedAtUtc { get; init; }

    public DateTime? PostedAtUtc { get; init; }
}
