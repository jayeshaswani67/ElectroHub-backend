
using Marketplace.Api.DTOs.Products;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/products")]
[AllowAnonymous]
public class ProductsController : ControllerBase
{
    private readonly ProductService _productService;

    public ProductsController(ProductService productService)
    {
        _productService = productService;
    }

    // GET /api/products
    // Optional: GET /api/products?categoryId=...
    [HttpGet]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? categoryId)
    {
        var products = await _productService.GetProductsAsync(
            categoryId);

        return Ok(products);
    }

    // GET /api/products/search
    // Example: /api/products/search?query=samsung
    [HttpGet("search")]
    public async Task<IActionResult> SearchProducts(
        [FromQuery] ProductSearchRequestDto request)
    {
        if (request.MinPriceInPaise < 0 ||
            request.MaxPriceInPaise < 0)
        {
            return BadRequest(new
            {
                message = "Price filters cannot be negative."
            });
        }

        if (request.MinPriceInPaise.HasValue &&
            request.MaxPriceInPaise.HasValue &&
            request.MinPriceInPaise > request.MaxPriceInPaise)
        {
            return BadRequest(new
            {
                message = "Minimum price cannot exceed maximum price."
            });
        }

        var products = await _productService.SearchProductsAsync(
            request);

        return Ok(products);
    }

    // GET /api/products/{slug}
    [HttpGet("{slug}")]
    public async Task<IActionResult> GetProductBySlug(string slug)
    {
        var product = await _productService.GetProductBySlugAsync(
            slug);

        if (product == null)
        {
            return NotFound(new
            {
                message = "Product not found."
            });
        }

        return Ok(product);
    }
}
