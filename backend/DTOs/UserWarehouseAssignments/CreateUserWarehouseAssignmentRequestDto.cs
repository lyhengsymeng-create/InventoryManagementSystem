using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.UserWarehouseAssignments;

public sealed class CreateUserWarehouseAssignmentRequestDto
{
    [Range(1, int.MaxValue)]
    public int UserId { get; init; }

    [Range(1, int.MaxValue)]
    public int WarehouseId { get; init; }
}
