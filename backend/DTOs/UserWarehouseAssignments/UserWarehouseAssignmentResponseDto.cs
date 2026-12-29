namespace backend.DTOs.UserWarehouseAssignments;

public sealed class UserWarehouseAssignmentResponseDto
{
    public int Id { get; init; }
    public int UserId { get; init; }
    public int WarehouseId { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public int AssignedByUserId { get; init; }
    public DateTime? DeactivatedAtUtc { get; init; }
    public int? DeactivatedByUserId { get; init; }
}
