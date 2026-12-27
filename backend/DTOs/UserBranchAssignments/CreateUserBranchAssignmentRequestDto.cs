using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.UserBranchAssignments;

public sealed class CreateUserBranchAssignmentRequestDto
{
    [Range(1, int.MaxValue)]
    public int UserId { get; init; }

    [Range(1, int.MaxValue)]
    public int BranchId { get; init; }
}