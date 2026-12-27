namespace backend.Models;

public sealed class UserBranchAssignment
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int BranchId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? DeactivatedAtUtc { get; set; }

    public int AssignedByUserId { get; set; }

    public int? DeactivatedByUserId { get; set; }
}