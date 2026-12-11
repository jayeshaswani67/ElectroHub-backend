
using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Orders;

public class CheckoutRequestDto
{
    [StringLength(500)]
    public string? ShippingAddress { get; set; }
}
