using Marketplace.Api.DTOs.Admin;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AdminService _adminService;

    public AdminController(AdminService adminService)
    {
        _adminService = adminService;
    }

    
    // DASHBOARD
    // GET /api/admin/dashboard
    

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var result = await _adminService.GetDashboardAsync();
        return Ok(result);
    }

    
    // SELLERS
    

    [HttpGet("sellers")]
    public async Task<IActionResult> GetSellers(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.GetSellersAsync(status, cancellationToken);
        return Ok(result);
    }

    [HttpGet("sellers/{id}")]
    public async Task<IActionResult> GetSellerById(
        string id,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.GetSellerByIdAsync(
            id,
            cancellationToken);

        if (result == null)
            return NotFound(new { message = "Seller not found." });

        return Ok(result);
    }

    [HttpPut("sellers/{id}")]
    [HttpPatch("sellers/{id}/approval")]
    public async Task<IActionResult> UpdateSellerApproval(
        string id,
        [FromBody] SellerApprovalRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _adminService.UpdateSellerApprovalAsync(
                id,
                request.SellerApprovalStatus,
                cancellationToken);

            if (result == null)
                return NotFound(new { message = "Seller not found." });

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    
    // CATEGORIES
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var result = await _adminService.GetCategoriesAsync();
        return Ok(result);
    }

    [HttpGet("categories/{id}")]
    public async Task<IActionResult> GetCategoryById(string id)
    {
        var result = await _adminService.GetCategoryByIdAsync(id);

        if (result == null)
            return NotFound(new { message = "Category not found." });

        return Ok(result);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(
        [FromBody] CreateCategoryRequest request)
    {
        try
        {
            var result = await _adminService.CreateCategoryAsync(request);

            return StatusCode(
                StatusCodes.Status201Created,
                result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("categories/{id}")]
    public async Task<IActionResult> UpdateCategory(
        string id,
        [FromBody] UpdateCategoryRequest request)
    {
        try
        {
            var result = await _adminService.UpdateCategoryAsync(
                id, request);

            if (result == null)
                return NotFound(new { message = "Category not found." });

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("categories/{id}")]
    public async Task<IActionResult> DeleteCategory(string id)
    {
        try
        {
            var result = await _adminService.DeleteCategoryAsync(id);

            if (!result)
                return NotFound(new { message = "Category not found." });

            return Ok(new
            {
                message = "Category deleted successfully."
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    
    // PRODUCTS
    

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts()
    {
        var result = await _adminService.GetProductsAsync();
        return Ok(result);
    }

    
    // ORDERS
    

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders()
    {
        var result = await _adminService.GetOrdersAsync();
        return Ok(result);
    }

    [HttpGet("orders/{id}")]
    public async Task<IActionResult> GetOrderById(string id)
    {
        var result = await _adminService.GetOrderByIdAsync(id);

        if (result == null)
            return NotFound(new { message = "Order not found." });

        return Ok(result);
    }
}