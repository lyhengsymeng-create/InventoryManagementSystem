
using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.StockMovements;

public class ReverseStockMovementRequestDto
{
    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Notes { get; set; }
}
