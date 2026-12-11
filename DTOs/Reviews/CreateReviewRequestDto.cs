
using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Reviews;

public class CreateReviewRequestDto
{
    [Required]
    public string ProductId { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    [Required]
    [StringLength(1000, MinimumLength = 3)]
    public string Comment { get; set; } = string.Empty;
}
