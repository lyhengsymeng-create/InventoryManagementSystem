
using backend.Models;

namespace backend.DTOs.StockMovements;

public class StockMovementResponseDto
{
    public int Id { get; init; }

    public string ReferenceNumber { get; init; } = string.Empty;

    public StockMovementType MovementType { get; init; }

    public StockMovementStatus Status { get; init; }

    public int? SourceWarehouseId { get; init; }

    public string? SourceWarehouseName { get; init; }

    public int? DestinationWarehouseId { get; init; }

    public string? DestinationWarehouseName { get; init; }

    public int? ReversalOfMovementId { get; init; }

    public string? Reason { get; init; }

    public string? Notes { get; init; }

    public int CreatedByUserId { get; init; }

    public string CreatedByUserName { get; init; } = string.Empty;

    public int? PostedByUserId { get; init; }

    public string? PostedByUserName { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime? PostedAtUtc { get; init; }

    public List<StockMovementItemResponseDto> Items { get; init; }
        = new();
}
