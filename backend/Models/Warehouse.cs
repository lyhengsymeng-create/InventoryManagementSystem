
namespace backend.Models;

public static class WarehouseTypes
{
    public const string CENTRAL = "CENTRAL";
    public const string BRANCH = "BRANCH";
    public const string REGIONAL = "REGIONAL";
}

public class Warehouse
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string WarehouseType { get; set; } = WarehouseTypes.CENTRAL;

    public int? OwnerBranchId { get; set; }

    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Branch? OwnerBranch { get; set; }

    public ICollection<WarehouseLocation> Locations { get; set; }
        = new List<WarehouseLocation>();

    public ICollection<WarehouseBranchAssignment> BranchAssignments { get; set; }
        = new List<WarehouseBranchAssignment>();
}
