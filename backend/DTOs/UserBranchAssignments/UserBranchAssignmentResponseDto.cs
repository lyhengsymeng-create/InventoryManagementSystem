namespace backend.DTOs.UserBranchAssignments;

public sealed class UserBranchAssignmentResponseDto
{
    public int Id { get; init; }
    public int UserId { get; init; }
    public int BranchId { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public int AssignedByUserId { get; init; }
    public DateTime? DeactivatedAtUtc { get; init; }
    public int? DeactivatedByUserId { get; init; }
}