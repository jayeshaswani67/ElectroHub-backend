using System.Security.Claims;
using Marketplace.Api.DTOs.Cart;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize(Roles = "Buyer")]
public class CartController : ControllerBase
{
    private readonly CartService _cartService;

    public CartController(CartService cartService)
    {
        _cartService = cartService;
    }

    private string GetBuyerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException(
                "Buyer identity not found.");
    }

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

    // -----------------------------------------
    // GET CART
    // GET /api/cart
    // -----------------------------------------

    [HttpGet]
    public Task<IActionResult> GetCart()
    {
        return Execute(async () =>
        {
            var result = await _cartService.GetCartAsync(
                GetBuyerId());

            return Ok(result);
        });
    }

    // -----------------------------------------
    // ADD ITEM
    // POST /api/cart/items
    // -----------------------------------------

    [HttpPost("items")]
    public Task<IActionResult> AddItem(
        [FromBody] AddCartItemRequest request)
    {
        return Execute(async () =>
        {
            var result = await _cartService.AddItemAsync(
                GetBuyerId(), request);

            return Ok(result);
        });
    }

    // -----------------------------------------
    // UPDATE QUANTITY
    // PATCH /api/cart/items/{id}
    // -----------------------------------------

    [HttpPatch("items/{id}")]
    public Task<IActionResult> UpdateItem(
        string id,
        [FromBody] UpdateCartItemRequest request)
    {
        return Execute(async () =>
        {
            var result = await _cartService.UpdateItemAsync(
                GetBuyerId(), id, request);

            if (result == null)
                return NotFound(new
                {
                    message = "Cart item not found."
                });

            return Ok(result);
        });
    }

    // -----------------------------------------
    // REMOVE ITEM
    // DELETE /api/cart/items/{id}
    // -----------------------------------------

    [HttpDelete("items/{id}")]
    public Task<IActionResult> RemoveItem(string id)
    {
        return Execute(async () =>
        {
            var result = await _cartService.RemoveItemAsync(
                GetBuyerId(), id);

            if (result == null)
                return NotFound(new
                {
                    message = "Cart item not found."
                });

            return Ok(result);
        });
    }
}