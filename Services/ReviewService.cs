
using Marketplace.Api.Data;
using Marketplace.Api.DTOs.Reviews;
using Marketplace.Api.Models;
using MongoDB.Driver;

namespace Marketplace.Api.Services;

public class ReviewService
{
    private readonly MongoDbContext _context;

    public ReviewService(MongoDbContext context)
    {
        _context = context;
    }

    // BUYER: Create a review
    public async Task<ReviewResponseDto> CreateReviewAsync(
        string buyerId,
        CreateReviewRequestDto request)
    {
        var product = await _context.Products
            .Find(x => x.Id == request.ProductId)
            .FirstOrDefaultAsync();

        if (product == null || product.Status != "Active")
            throw new InvalidOperationException(
                "Product not found or unavailable.");

        // Verify that this buyer has purchased this product
        // and that the order has been delivered.
        var deliveredOrderFilter = Builders<Order>.Filter.And(
            Builders<Order>.Filter.Eq(x => x.BuyerId, buyerId),
            Builders<Order>.Filter.Eq(x => x.OrderStatus, "Delivered"),
            Builders<Order>.Filter.ElemMatch(
                x => x.Items,
                item => item.ProductId == request.ProductId));

        var deliveredOrder = await _context.Orders
            .Find(deliveredOrderFilter)
            .FirstOrDefaultAsync();

        if (deliveredOrder == null)
            throw new InvalidOperationException(
                "You can review this product only after it has been delivered.");

        // Prevent duplicate reviews
        var existingReview = await _context.Reviews
            .Find(x => x.BuyerId == buyerId &&
                       x.ProductId == request.ProductId)
            .FirstOrDefaultAsync();

        if (existingReview != null)
            throw new InvalidOperationException(
                "You have already reviewed this product.");

        var review = new Review
        {
            BuyerId = buyerId,
            ProductId = request.ProductId,
            Rating = request.Rating,
            Comment = request.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _context.Reviews.InsertOneAsync(review);

        var buyer = await _context.Users
            .Find(x => x.Id == buyerId)
            .FirstOrDefaultAsync();

        return new ReviewResponseDto
        {
            Id = review.Id,
            ProductId = review.ProductId,
            BuyerId = review.BuyerId,
            BuyerName = buyer?.FullName ?? "Buyer",
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };
    }

    // PUBLIC: Get reviews for a product
    public async Task<ProductReviewSummaryDto> GetProductReviewsAsync(
        string productId)
    {
        var product = await _context.Products
            .Find(x => x.Id == productId && x.Status == "Active")
            .FirstOrDefaultAsync();

        if (product == null)
            throw new KeyNotFoundException("Product not found.");

        var reviews = await _context.Reviews
            .Find(x => x.ProductId == productId)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        var result = new List<ReviewResponseDto>();

        foreach (var review in reviews)
        {
            var buyer = await _context.Users
                .Find(x => x.Id == review.BuyerId)
                .FirstOrDefaultAsync();

            result.Add(new ReviewResponseDto
            {
                Id = review.Id,
                ProductId = review.ProductId,
                BuyerId = review.BuyerId,
                BuyerName = buyer?.FullName ?? "Buyer",
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            });
        }

        return new ProductReviewSummaryDto
        {
            ProductId = productId,
            TotalReviews = result.Count,
            AverageRating = result.Count == 0
                ? 0
                : Math.Round(result.Average(x => x.Rating), 1),
            Reviews = result
        };
    }
}
