
namespace backend.Models;

public class Branch
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<Warehouse> OwnedWarehouses { get; set; }
        = new List<Warehouse>();

    public ICollection<WarehouseBranchAssignment> WarehouseAssignments { get; set; }
        = new List<WarehouseBranchAssignment>();
}
