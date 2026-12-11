
namespace Marketplace.Api.DTOs.Products;

public class ProductSearchRequestDto
{
    public string? Query { get; set; }
    public string? CategoryId { get; set; }
    public long? MinPriceInPaise { get; set; }
    public long? MaxPriceInPaise { get; set; }
}
