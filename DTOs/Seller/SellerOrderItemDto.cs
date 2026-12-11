namespace Marketplace.Api.DTOs.Seller;

public class SellerOrderItemDto
{
    public string ProductId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public long UnitPriceInPaise { get; set; }
    public int Quantity { get; set; }

    public long SubtotalInPaise =>
        UnitPriceInPaise * Quantity;
}