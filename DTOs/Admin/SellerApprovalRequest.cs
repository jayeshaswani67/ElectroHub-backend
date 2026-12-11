using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Admin;

/// <summary>Decision to apply to a seller application.</summary>
public sealed record SellerApprovalRequest
{
    [Required]
    [RegularExpression(
        "^(Approved|Rejected)$",
        ErrorMessage = "SellerApprovalStatus must be Approved or Rejected.")]
    public required string SellerApprovalStatus { get; init; }
}
