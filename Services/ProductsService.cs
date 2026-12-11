
using Marketplace.Api.Data;
using Marketplace.Api.DTOs.Products;
using Marketplace.Api.Models;
using MongoDB.Driver;
using System.Text.RegularExpressions;


namespace Marketplace.Api.Services;

public class ProductService
{
    private readonly MongoDbContext _context;

    public ProductService(MongoDbContext context)
    {
        _context = context;
    }

    // GET /api/products
    public async Task<List<ProductResponseDto>> GetProductsAsync(
        string? categoryId = null)
    {
        var filter = Builders<Product>.Filter.Eq(
            x => x.Status, "Active");

        if (!string.IsNullOrWhiteSpace(categoryId))
        {
            filter &= Builders<Product>.Filter.Eq(
                x => x.CategoryId, categoryId);
        }

        var products = await _context.Products
            .Find(filter)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        return await MapProductsAsync(products);
    }

    // GET /api/products/{slug}
    public async Task<ProductResponseDto?> GetProductBySlugAsync(
        string slug)
    {
        var product = await _context.Products
            .Find(x => x.Slug == slug && x.Status == "Active")
            .FirstOrDefaultAsync();

        if (product == null)
            return null;

        if (!await IsProductVisibleAsync(product))
            return null;

        return await MapProductAsync(product);
    }

    // GET /api/products/search
    public async Task<List<ProductResponseDto>> SearchProductsAsync(
        ProductSearchRequestDto request)
    {
        var filter = Builders<Product>.Filter.Eq(
            x => x.Status, "Active");

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var search = request.Query.Trim();

            var searchFilter = Builders<Product>.Filter.Or(
                Builders<Product>.Filter.Regex(
                    x => x.Name,
                    new MongoDB.Bson.BsonRegularExpression(
                    
                            Regex.Escape(search), "i")),

                Builders<Product>.Filter.Regex(
                    x => x.Description,
                    new MongoDB.Bson.BsonRegularExpression(
                            Regex.Escape(search), "i")),

                Builders<Product>.Filter.Regex(
                    x => x.SKU,
                    new MongoDB.Bson.BsonRegularExpression(
                            Regex.Escape(search), "i"))
            );

            filter &= searchFilter;
        }

        if (!string.IsNullOrWhiteSpace(request.CategoryId))
        {
            filter &= Builders<Product>.Filter.Eq(
                x => x.CategoryId, request.CategoryId);
        }

        if (request.MinPriceInPaise.HasValue)
        {
            filter &= Builders<Product>.Filter.Gte(
                x => x.PriceInPaise,
                request.MinPriceInPaise.Value);
        }

        if (request.MaxPriceInPaise.HasValue)
        {
            filter &= Builders<Product>.Filter.Lte(
                x => x.PriceInPaise,
                request.MaxPriceInPaise.Value);
        }

        var products = await _context.Products
            .Find(filter)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        var visibleProducts = new List<Product>();

        foreach (var product in products)
        {
            if (await IsProductVisibleAsync(product))
                visibleProducts.Add(product);
        }

        return await MapProductsAsync(visibleProducts);
    }

    // Ensure the category and seller are active
    private async Task<bool> IsProductVisibleAsync(Product product)
    {
        var category = await _context.Categories
            .Find(x => x.Id == product.CategoryId &&
                       x.Status == "Active")
            .FirstOrDefaultAsync();

        if (category == null)
            return false;

        var seller = await _context.Users
            .Find(x => x.Id == product.SellerId &&
                       x.Status == "Active" &&
                       x.SellerApprovalStatus == "Approved")
            .FirstOrDefaultAsync();

        return seller != null;
    }

    private async Task<List<ProductResponseDto>> MapProductsAsync(
        List<Product> products)
    {
        var result = new List<ProductResponseDto>();

        foreach (var product in products)
        {
            if (await IsProductVisibleAsync(product))
                result.Add(await MapProductAsync(product));
        }

        return result;
    }

    private async Task<ProductResponseDto> MapProductAsync(
        Product product)
    {
        var category = await _context.Categories
            .Find(x => x.Id == product.CategoryId)
            .FirstOrDefaultAsync();

        var seller = await _context.Users
            .Find(x => x.Id == product.SellerId)
            .FirstOrDefaultAsync();

        return new ProductResponseDto
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            Description = product.Description,
            CategoryId = product.CategoryId,
            CategoryName = category?.Name ?? "Unknown",
            SellerId = product.SellerId,
            SellerName = seller?.FullName ?? "Unknown seller",
            SKU = product.SKU,
            PriceInPaise = product.PriceInPaise,
            Stock = product.Stock,
            Images = product.Images,
            Specifications = product.Specifications,
            Status = product.Status,
            CreatedAt = product.CreatedAt
        };
    }
}
