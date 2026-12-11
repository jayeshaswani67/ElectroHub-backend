
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Marketplace.Api.Models;

public class Order
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    public string BuyerId { get; set; } = string.Empty;

    public List<OrderItem> Items { get; set; } = new();

    public long TotalAmountInPaise { get; set; }

    public string PaymentStatus { get; set; } = "Pending";
    public string OrderStatus { get; set; } = "Pending";


    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? ShippingAddress { get; internal set; }
}

public class OrderItem
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string ProductId { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    public string SellerId { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;
    public long UnitPriceInPaise { get; set; }
    public int Quantity { get; set; }
}
