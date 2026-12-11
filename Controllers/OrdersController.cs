
using System.Security.Claims;
using Marketplace.Api.DTOs.Orders;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
public class OrderController : ControllerBase
{
    private readonly OrderService _orderService;

    public OrderController(OrderService orderService)
    {
        _orderService = orderService;
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new InvalidOperationException(
                "User ID claim is missing.");
    }

    // POST /api/orders/checkout
    [HttpPost("api/orders/checkout")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> Checkout(
        [FromBody] CheckoutRequestDto request)
    {
        try
        {
            var order = await _orderService.CheckoutAsync(
                GetUserId(), request);

            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET /api/orders
    [HttpGet("api/orders")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> GetBuyerOrders()
    {
        var orders = await _orderService.GetBuyerOrdersAsync(
            GetUserId());

        return Ok(orders);
    }

    // GET /api/orders/{id}
    [HttpGet("api/orders/{id}")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> GetBuyerOrderById(string id)
    {
        var order = await _orderService.GetBuyerOrderByIdAsync(
            GetUserId(), id);

        if (order == null)
            return NotFound(new { message = "Order not found." });

        return Ok(order);
    }

    // PATCH /api/orders/{id}/cancel
    [HttpPatch("api/orders/{id}/cancel")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> CancelOrder(string id)
    {
        try
        {
            var cancelled = await _orderService.CancelBuyerOrderAsync(
                GetUserId(), id);

            if (!cancelled)
                return NotFound(new { message = "Order not found." });

            return Ok(new { message = "Order cancelled successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

}
