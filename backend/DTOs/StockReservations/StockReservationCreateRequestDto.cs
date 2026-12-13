using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.StockReservations;

public class StockReservationCreateRequestDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    [Range(1, int.MaxValue)]
    public int WarehouseLocationId { get; init; }

    [Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal Quantity { get; init; }

    [MaxLength(500)]
    public string? Reason { get; init; }

    [MaxLength(1000)]
    public string? Notes { get; init; }
}