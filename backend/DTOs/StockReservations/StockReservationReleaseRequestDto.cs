using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.StockReservations;

public class StockReservationReleaseRequestDto
{
    [Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal Quantity { get; init; }
}