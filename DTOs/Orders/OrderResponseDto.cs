
namespace Marketplace.Api.DTOs.Orders;

public class OrderResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string OrderNumber { get; set; } = string.Empty;
    public string BuyerId { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public List<OrderItemResponseDto> Items { get; set; } = new();
    public long TotalAmountInPaise { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string OrderStatus { get; set; } = string.Empty;
    public string? ShippingAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class OrderItemResponseDto
{
    public string ProductId { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public long UnitPriceInPaise { get; set; }
    public int Quantity { get; set; }
    public long SubtotalInPaise { get; set; }
}
