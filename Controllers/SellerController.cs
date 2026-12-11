using System.Security.Claims;
using Marketplace.Api.DTOs.Seller;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/seller")]
[Authorize(Roles = "Seller")]
public class SellerController : ControllerBase
{
    private readonly SellerService _sellerService;

    public SellerController(SellerService sellerService)
    {
        _sellerService = sellerService;
    }

    [HttpGet("application/status")]
    public async Task<IActionResult> GetApplicationStatus(
        CancellationToken cancellationToken)
    {
        var result = await _sellerService.GetApplicationStatusAsync(
            GetSellerId(),
            cancellationToken);

        return result == null
            ? NotFound(new { message = "Seller application not found." })
            : Ok(result);
    }

    private string GetSellerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException(
                "Seller identity not found.");
    }

    // Converts service authorization failures into HTTP 403 responses.
    private async Task<IActionResult> Execute(
        Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    
    // DASHBOARD
    // GET /api/seller/dashboard
    

    [HttpGet("dashboard")]
    public Task<IActionResult> GetDashboard()
    {
        return Execute(async () =>
        {
            var result = await _sellerService.GetDashboardAsync(
                GetSellerId());

            return Ok(result);
        });
    }

    
    // PROFILE
    

    [HttpGet("profile")]
    public Task<IActionResult> GetProfile()
    {
        return Execute(async () =>
        {
            var result = await _sellerService.GetProfileAsync(
                GetSellerId());

            return Ok(result);
        });
    }

    [HttpPost("profile")]
    public Task<IActionResult> SubmitProfile(
        [FromBody] UpdateSellerProfileRequest request,
        CancellationToken cancellationToken)
    {
        return Execute(async () =>
        {
            var result = await _sellerService.SubmitProfileAsync(
                GetSellerId(),
                request,
                cancellationToken);

            return Ok(result);
        });
    }

    [HttpPut("profile")]
    public Task<IActionResult> UpdateProfile(
        [FromBody] UpdateSellerProfileRequest request,
        CancellationToken cancellationToken)
    {
        return Execute(async () =>
        {
            var result = await _sellerService.UpdateProfileAsync(
                GetSellerId(),
                request,
                cancellationToken);

            return Ok(result);
        });
    }

    
    // PRODUCTS

    [HttpGet("products")]
    public Task<IActionResult> GetProducts()
    {
        return Execute(async () =>
        {
            var result = await _sellerService.GetProductsAsync(
                GetSellerId());

            return Ok(result);
        });
    }

    [HttpPost("products")]
    public Task<IActionResult> CreateProduct(
        [FromBody] CreateSellerProductRequest request)
    {
        return Execute(async () =>
        {
            var result = await _sellerService.CreateProductAsync(
                GetSellerId(), request);

            return StatusCode(
                StatusCodes.Status201Created,
                result);
        });
    }

    [HttpPut("products/{id}")]
    public Task<IActionResult> UpdateProduct(
        string id,
        [FromBody] UpdateSellerProductRequest request)
    {
        return Execute(async () =>
        {
            var result = await _sellerService.UpdateProductAsync(
                GetSellerId(), id, request);

            if (result == null)
                return NotFound(new
                {
                    message = "Product not found."
                });

            return Ok(result);
        });
    }

    [HttpDelete("products/{id}")]
    public Task<IActionResult> DeleteProduct(string id)
    {
        return Execute(async () =>
        {
            var result = await _sellerService.DeleteProductAsync(
                GetSellerId(), id);

            if (!result)
                return NotFound(new
                {
                    message = "Product not found."
                });

            return Ok(new
            {
                message = "Product archived successfully."
            });
        });
    }

    
    // INVENTORY
    

    [HttpPatch("inventory/{id}")]
    public Task<IActionResult> UpdateInventory(
        string id,
        [FromBody] UpdateInventoryRequest request)
    {
        return Execute(async () =>
        {
            var result = await _sellerService.UpdateInventoryAsync(
                GetSellerId(), id, request);

            if (!result)
                return NotFound(new
                {
                    message = "Product not found."
                });

            return Ok(new
            {
                message = "Inventory updated successfully.",
                stock = request.Stock
            });
        });
    }

    
    // ORDERS
    

    [HttpGet("orders")]
    public Task<IActionResult> GetOrders()
    {
        return Execute(async () =>
        {
            var result = await _sellerService.GetOrdersAsync(
                GetSellerId());

            return Ok(result);
        });
    }

    [HttpGet("orders/{id}")]
    public Task<IActionResult> GetOrderById(string id)
    {
        return Execute(async () =>
        {
            var result = await _sellerService.GetOrderByIdAsync(
                GetSellerId(), id);

            if (result == null)
                return NotFound(new
                {
                    message = "Order not found."
                });

            return Ok(result);
        });
    }

    
    // PAYOUTS
    

    [HttpGet("payouts")]
    public Task<IActionResult> GetPayouts()
    {
        return Execute(async () =>
        {
            var result = await _sellerService.GetPayoutsAsync(
                GetSellerId());

            return Ok(result);
        });
    }
}