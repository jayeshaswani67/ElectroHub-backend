
using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Auth;

public class RegisterRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(Buyer|Seller)$",
        ErrorMessage = "Role must be Buyer or Seller.")]
    public string Role { get; set; } = "Buyer";
}
