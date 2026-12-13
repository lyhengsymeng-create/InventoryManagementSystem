namespace backend.DTOs.StockMovements;

public class StockMovementListResponseDto

{
    // To retry list all of StockMovementListItemResponseDto
    public IReadOnlyList<StockMovementListItemResponseDto> Items
    { get; set; } = Array.Empty<StockMovementListItemResponseDto>();

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }
}
