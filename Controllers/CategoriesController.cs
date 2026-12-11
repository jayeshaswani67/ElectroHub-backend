
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
public class CategoryController : ControllerBase
{
    private readonly CategoryService _categoryService;

    public CategoryController(CategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    // GET: /api/categories
    // Public buyer storefront endpoint
    [HttpGet("api/categories")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicCategories()
    {
        var categories =
            await _categoryService.GetPublicCategoriesAsync();

        return Ok(categories);
    }
}
