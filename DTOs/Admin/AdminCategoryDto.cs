using System.ComponentModel.DataAnnotations;

namespace Marketplace.Api.DTOs.Admin;

public class AdminCategoryDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ParentCategoryId { get; set; }
    public List<string> Specifications { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}



public class CreateCategoryRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    public string? ParentCategoryId { get; set; }

    public List<string> Specifications { get; set; } = new();

    [RegularExpression("^(Active|Inactive)$")]
    public string Status { get; set; } = "Active";
}



public class UpdateCategoryRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    public string? ParentCategoryId { get; set; }

    public List<string> Specifications { get; set; } = new();

    [RegularExpression("^(Active|Inactive)$")]
    public string Status { get; set; } = "Active";
}