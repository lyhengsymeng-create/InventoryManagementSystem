
using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.StockMovements;

public class StockMovementItemRequestDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    public int? SourceLocationId { get; set; }

    public int? DestinationLocationId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal Quantity { get; set; }
}
