namespace Marketplace.Api.DTOs.Admin;

public class AdminDashboardDto
{
    public long TotalUsers { get; set; }
    public long TotalSellers { get; set; }
    public long PendingSellers { get; set; }
    public long TotalProducts { get; set; }
    public long PendingProducts { get; set; }
    public long TotalOrders { get; set; }
    public long TotalCategories { get; set; }
    public long TotalRevenueInPaise { get; set; }
}