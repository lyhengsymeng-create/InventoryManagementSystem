
using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.StockReconciliations;

public class UpdateStockReconciliationCountRequestDto
{
    [Required]
    [Range(
        typeof(decimal), "0", "999999999999999.999")]
    public decimal CountedQuantity { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
