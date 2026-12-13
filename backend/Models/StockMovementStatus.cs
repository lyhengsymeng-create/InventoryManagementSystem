
namespace backend.Models;

public enum StockMovementStatus
{
    Draft = 0,
    Posted = 1,
    Cancelled = 2,
    PartiallyDispatched = 3,
    InTransit = 4,
    PartiallyReceived = 5
}
