
namespace backend.Models;

public enum StockMovementType
{
    Undefined = 0,
    OpeningStock = 1,
    StockIn = 2,
    StockOut = 3,
    AdjustmentIn = 4,
    AdjustmentOut = 5,
    Transfer = 6,
    Reversal = 7,
    StockConditionTransfer = 8
}
