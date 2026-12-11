using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Cart;

public class AddCartItemRequest
{
    [Required]
    public string ProductId { get; set; } = string.Empty;

    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;
}


public class UpdateCartItemRequest
{
    [Range(1, 1000)]
    public int Quantity { get; set; }
}


public class CartItemResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string ProductId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public long UnitPriceInPaise { get; set; }
    public int Quantity { get; set; }
    public int AvailableStock { get; set; }
    public List<string> Images { get; set; } = new();

    public long SubtotalInPaise =>
        UnitPriceInPaise * Quantity;
}


public class CartResponseDto
{
    public string Id { get; set; } = string.Empty;
    public List<CartItemResponseDto> Items { get; set; } = new();

    public long TotalAmountInPaise =>
        Items.Sum(x => x.SubtotalInPaise);

    public int TotalItems =>
        Items.Sum(x => x.Quantity);
}