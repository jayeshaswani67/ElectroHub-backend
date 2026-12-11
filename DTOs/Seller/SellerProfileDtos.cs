using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Seller;

public class SellerProfileDto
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


public class UpdateSellerProfileRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string SellerName { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string LegalName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string StoreName { get; set; } = string.Empty;

    [StringLength(2000)]
    public string StoreDescription { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string LocationAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string State { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    [RegularExpression(@"^[0-9]{6}$",
        ErrorMessage = "PinCode must contain 6 digits.")]
    public string PinCode { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [StringLength(30)]
    public string GstNumber { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[A-Z]{5}[0-9]{4}[A-Z]{1}$",
        ErrorMessage = "PanNumber must be a valid PAN number.")]
    [StringLength(10, MinimumLength = 10)]
    public string PanNumber { get; set; } = string.Empty;
}