namespace Marketplace.Api.DTOs.Seller;

public class SellerDashboardDto
{
    public long TotalProducts { get; set; }
    public long ActiveProducts { get; set; }
    public long PendingProducts { get; set; }
    public long OutOfStockProducts { get; set; }
    public long TotalOrders { get; set; }
    public long PendingOrders { get; set; }
    public long CompletedOrders { get; set; }
    public long TotalEarningsInPaise { get; set; }
}