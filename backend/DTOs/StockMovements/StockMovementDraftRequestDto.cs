
using System.ComponentModel.DataAnnotations;
using backend.Models;

namespace backend.DTOs.StockMovements;

public class StockMovementDraftRequestDto : IValidatableObject
{
    [EnumDataType(typeof(StockMovementType))]
    public StockMovementType MovementType { get; set; }

    public int? SourceWarehouseId { get; set; }

    public int? DestinationWarehouseId { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1)]
    public List<StockMovementItemRequestDto> Items { get; set; }
        = new();

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (!Enum.IsDefined(MovementType) ||
            MovementType == StockMovementType.Undefined)
        {
            yield return new ValidationResult(
                "A valid stock movement type is required.",
                [nameof(MovementType)]);
        }

        if (SourceWarehouseId.HasValue && SourceWarehouseId <= 0)
        {
            yield return new ValidationResult(
                "Source warehouse ID must be greater than zero.",
                [nameof(SourceWarehouseId)]);
        }

        if (DestinationWarehouseId.HasValue &&
            DestinationWarehouseId <= 0)
        {
            yield return new ValidationResult(
                "Destination warehouse ID must be greater than zero.",
                [nameof(DestinationWarehouseId)]);
        }

        if (SourceWarehouseId.HasValue &&
            SourceWarehouseId == DestinationWarehouseId &&
            MovementType != StockMovementType.StockConditionTransfer)
        {
            yield return new ValidationResult(
                "Source and destination warehouses must be different.",
                [nameof(SourceWarehouseId),
                 nameof(DestinationWarehouseId)]);
        }
    }
}
