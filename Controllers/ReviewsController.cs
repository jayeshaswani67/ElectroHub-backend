
using System.Security.Claims;
using Marketplace.Api.DTOs.Reviews;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
public class ReviewController : ControllerBase
{
    private readonly ReviewService _reviewService;

    public ReviewController(ReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new InvalidOperationException(
                "User ID claim is missing.");
    }

    // POST /api/reviews
    [HttpPost("api/reviews")]
    [Authorize(Roles = "Buyer")]
    public async Task<IActionResult> CreateReview(
        [FromBody] CreateReviewRequestDto request)
    {
        try
        {
            var review = await _reviewService.CreateReviewAsync(
                GetUserId(), request);

            return Ok(review);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET /api/products/{productId}/reviews
    [HttpGet("api/products/{productId}/reviews")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProductReviews(string productId)
    {
        try
        {
            var reviews = await _reviewService.GetProductReviewsAsync(
                productId);

            return Ok(reviews);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
