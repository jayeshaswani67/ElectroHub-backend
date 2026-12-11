
namespace Marketplace.Api.DTOs.Auth;

public class AuthResponse
{
    public string Message { get; set; } = string.Empty;

    public string? AccessToken { get; set; }

    public string? UserId { get; set; }

    public string? FullName { get; set; }

    public string? Email { get; set; }

    public string? Role { get; set; }

    public string? SellerApprovalStatus { get; set; }

    // Development/testing only. Never expose in production.
    public string? DevelopmentResetToken { get; set; }
}
