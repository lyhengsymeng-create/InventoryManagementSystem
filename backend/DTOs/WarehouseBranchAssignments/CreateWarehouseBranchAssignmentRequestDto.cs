
using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.WarehouseBranchAssignments;

public sealed class CreateWarehouseBranchAssignmentRequestDto
{
    [Range(1, int.MaxValue)]
    public int WarehouseId { get; init; }

    [Range(1, int.MaxValue)]
    public int BranchId { get; init; }
}
