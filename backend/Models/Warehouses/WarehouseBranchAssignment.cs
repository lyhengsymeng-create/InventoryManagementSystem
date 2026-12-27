
namespace backend.Models;

public class WarehouseBranchAssignment
{
    public int Id { get; set; }

    public int WarehouseId { get; set; }

    public int BranchId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? DeactivatedAtUtc { get; set; }

    public Warehouse Warehouse { get; set; } = null!;

    public Branch Branch { get; set; } = null!;
}
