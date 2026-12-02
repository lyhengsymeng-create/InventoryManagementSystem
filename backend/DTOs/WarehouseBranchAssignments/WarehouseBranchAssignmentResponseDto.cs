
namespace backend.DTOs.WarehouseBranchAssignments;

public sealed class WarehouseBranchAssignmentResponseDto
{
    public int Id { get; init; }

    public int WarehouseId { get; init; }

    public string WarehouseCode { get; init; } = string.Empty;

    public string WarehouseName { get; init; } = string.Empty;

    public int BranchId { get; init; }

    public string BranchCode { get; init; } = string.Empty;

    public string BranchName { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime? DeactivatedAtUtc { get; init; }
}
