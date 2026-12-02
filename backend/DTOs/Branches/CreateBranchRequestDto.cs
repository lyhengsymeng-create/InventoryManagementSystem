using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Branches;

public sealed class CreateBranchRequestDto
{
    [Required]
    [StringLength(30, MinimumLength = 2)]
    [RegularExpression(
        @"^[A-Za-z0-9][A-Za-z0-9_-]*$",
        ErrorMessage = "Branch code contains invalid characters.")]
    public string Code { get; init; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Address { get; init; }
}