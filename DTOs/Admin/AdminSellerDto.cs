namespace Marketplace.Api.DTOs.Admin;

public class AdminSellerDto
{
    public string Id { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public string LegalName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string StoreDescription { get; set; } = string.Empty;
    public string LocationAddress { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string GstNumber { get; set; } = string.Empty;
    public string PanNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string SellerApprovalStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}