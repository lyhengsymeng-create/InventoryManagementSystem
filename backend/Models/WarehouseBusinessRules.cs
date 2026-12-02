
namespace backend.Models;

public static class WarehouseBusinessRules
{
    public static bool IsValidWarehouseType(string? type)
    {
        return type is WarehouseTypes.CENTRAL
            or WarehouseTypes.BRANCH
            or WarehouseTypes.REGIONAL;
    }

    public static bool IsValidLocationType(string? type)
    {
        return type is WarehouseLocationTypes.SELLABLE
            or WarehouseLocationTypes.DAMAGED
            or WarehouseLocationTypes.QUARANTINE;
    }

    public static bool IsValidOwnership(
        string warehouseType,
        int? ownerBranchId)
    {
        return warehouseType switch
        {
            WarehouseTypes.CENTRAL => ownerBranchId is null,
            WarehouseTypes.BRANCH => ownerBranchId is not null,
            WarehouseTypes.REGIONAL => true,
            _ => false
        };
    }
}
