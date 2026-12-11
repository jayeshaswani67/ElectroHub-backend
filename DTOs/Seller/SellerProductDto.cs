using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Seller;

public class SellerProductDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryId { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public long PriceInPaise { get; set; }
    public int Stock { get; set; }
    public List<string> Images { get; set; } = new();
    public Dictionary<string, string> Specifications { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}


public class CreateSellerProductRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string CategoryId { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string SKU { get; set; } = string.Empty;

    [Range(1, 100000000)]
    public long PriceInPaise { get; set; }

    [Range(0, 1000000)]
    public int Stock { get; set; }

    public List<string> Images { get; set; } = new();

    public Dictionary<string, string> Specifications { get; set; } = new();
}

public class UpdateSellerProductRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string CategoryId { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string SKU { get; set; } = string.Empty;

    [Range(1, 100000000)]
    public long PriceInPaise { get; set; }

    [Range(0, 1000000)]
    public int Stock { get; set; }

    public List<string> Images { get; set; } = new();

    public Dictionary<string, string> Specifications { get; set; } = new();
}