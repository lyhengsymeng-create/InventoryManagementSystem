
using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Warehouses;

public sealed class CreateWarehouseRequestDto
{
    [Required]
    [StringLength(30, MinimumLength = 2)]
    [RegularExpression(
        @"^[A-Za-z0-9][A-Za-z0-9_-]*$",
        ErrorMessage = "Warehouse code contains invalid characters.")]
    public string Code { get; init; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string WarehouseType { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? OwnerBranchId { get; init; }

    [StringLength(500)]
    public string? Address { get; init; }
}
