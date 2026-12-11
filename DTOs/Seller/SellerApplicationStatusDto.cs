namespace Marketplace.Api.DTOs.Seller;

/// <summary>Approval status for the authenticated seller's application.</summary>
public sealed record SellerApplicationStatusDto(
    string SellerId,
    string SellerApprovalStatus);
