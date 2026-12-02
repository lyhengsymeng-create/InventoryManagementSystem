
namespace backend.Models;

public static class WarehouseLocationTypes
{
    public const string SELLABLE = "SELLABLE";
    public const string DAMAGED = "DAMAGED";
    public const string QUARANTINE = "QUARANTINE";
}

public class WarehouseLocation
{
    public int Id { get; set; }

    public int WarehouseId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string LocationType { get; set; }
        = WarehouseLocationTypes.SELLABLE;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Warehouse Warehouse { get; set; } = null!;

    public ICollection<InventoryBalance> InventoryBalances { get; set; }
        = new List<InventoryBalance>();
}
