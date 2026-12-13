
using System.ComponentModel.DataAnnotations;
using backend.Models;

namespace backend.DTOs.StockMovements;

public class StockMovementQueryDto
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;

    [StringLength(100)]
    public string? Search { get; set; }

    public StockMovementType? MovementType { get; set; }

    public StockMovementStatus? Status { get; set; }

    public int? SourceWarehouseId { get; set; }

    public int? DestinationWarehouseId { get; set; }

    public DateTime? FromDateUtc { get; set; }

    public DateTime? ToDateUtc { get; set; }

    public string SortBy { get; set; } = "CreatedAtUtc";

    public string SortOrder { get; set; } = "desc";
}
