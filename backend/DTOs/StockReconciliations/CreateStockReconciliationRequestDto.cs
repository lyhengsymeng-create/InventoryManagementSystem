
using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.StockReconciliations;

public class CreateStockReconciliationRequestDto
{
    [Range(1, int.MaxValue)]
    public int WarehouseLocationId { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }
}
