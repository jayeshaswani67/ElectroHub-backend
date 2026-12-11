
namespace Marketplace.Api.DTOs.Products;

public class ProductResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryId { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public long PriceInPaise { get; set; }
    public int Stock { get; set; }
    public List<string> Images { get; set; } = new();
    public Dictionary<string, string> Specifications { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
