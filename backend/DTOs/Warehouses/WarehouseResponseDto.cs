
namespace backend.DTOs.Warehouses;

public sealed class WarehouseResponseDto
{
    public int Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string WarehouseType { get; init; } = string.Empty;

    public int? OwnerBranchId { get; init; }

    public string? OwnerBranchCode { get; init; }

    public string? OwnerBranchName { get; init; }

    public string? Address { get; init; }

    public bool IsActive { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime? UpdatedAtUtc { get; init; }
}
