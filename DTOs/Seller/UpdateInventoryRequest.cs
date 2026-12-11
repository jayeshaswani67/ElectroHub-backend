using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Seller;

public class UpdateInventoryRequest
{
    [Range(0, 1000000)]
    public int Stock { get; set; }
}