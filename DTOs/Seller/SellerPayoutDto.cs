namespace Marketplace.Api.DTOs.Seller;

public class SellerPayoutDto
{
    public string OrderId { get; set; } = string.Empty;
    public string OrderNumber { get; set; } = string.Empty;
    public long EarningsInPaise { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
}