namespace backend.DTOs;

public class ProductResponseDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string SKU { get; init; } = string.Empty;

    public decimal UnitPrice { get; init; }

    public int Quantity { get; init; }

    public int? CategoryId { get; init; }
}