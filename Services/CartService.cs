using Marketplace.Api.Data;
using Marketplace.Api.DTOs.Cart;
using Marketplace.Api.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Marketplace.Api.Services;

public class CartService
{
    private readonly MongoDbContext _db;

    public CartService(MongoDbContext db)
    {
        _db = db;
    }

    // -----------------------------------------
    // GET CART
    // -----------------------------------------

    public async Task<CartResponseDto> GetCartAsync(string buyerId)
    {
        await ValidateBuyerAsync(buyerId);

        var cart = await GetOrCreateCartAsync(buyerId);

        return await MapCartAsync(cart);
    }

    // -----------------------------------------
    // ADD ITEM
    // -----------------------------------------

    public async Task<CartResponseDto> AddItemAsync(
        string buyerId,
        AddCartItemRequest request)
    {
        await ValidateBuyerAsync(buyerId);

        if (!ObjectId.TryParse(request.ProductId, out _))
            throw new InvalidOperationException(
                "Invalid product ID.");

        var product = await GetAvailableProductAsync(
            request.ProductId);

        if (product.Stock < request.Quantity)
            throw new InvalidOperationException(
                "Insufficient stock available.");

        var cart = await GetOrCreateCartAsync(buyerId);

        var existingItem = cart.Items.FirstOrDefault(
            x => x.ProductId == request.ProductId);

        if (existingItem != null)
        {
            var newQuantity = existingItem.Quantity + request.Quantity;

            if (newQuantity > product.Stock)
                throw new InvalidOperationException(
                    "Requested quantity exceeds available stock.");

            existingItem.Quantity = newQuantity;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                ProductId = request.ProductId,
                Quantity = request.Quantity
            });
        }

        cart.UpdatedAt = DateTime.UtcNow;

        await _db.Carts.ReplaceOneAsync(
            x => x.Id == cart.Id && x.BuyerId == buyerId,
            cart);

        return await MapCartAsync(cart);
    }

    // -----------------------------------------
    // UPDATE ITEM QUANTITY
    // -----------------------------------------

    public async Task<CartResponseDto?> UpdateItemAsync(
        string buyerId,
        string productId,
        UpdateCartItemRequest request)
    {
        await ValidateBuyerAsync(buyerId);

        if (!ObjectId.TryParse(productId, out _))
            return null;

        var cart = await _db.Carts
            .Find(x => x.BuyerId == buyerId)
            .FirstOrDefaultAsync();

        if (cart == null)
            return null;

        var item = cart.Items.FirstOrDefault(
            x => x.ProductId == productId);

        if (item == null)
            return null;

        var product = await GetAvailableProductAsync(productId);

        if (request.Quantity > product.Stock)
            throw new InvalidOperationException(
                "Requested quantity exceeds available stock.");

        item.Quantity = request.Quantity;
        cart.UpdatedAt = DateTime.UtcNow;

        await _db.Carts.ReplaceOneAsync(
            x => x.Id == cart.Id && x.BuyerId == buyerId,
            cart);

        return await MapCartAsync(cart);
    }

    // -----------------------------------------
    // REMOVE ITEM
    // -----------------------------------------

    public async Task<CartResponseDto?> RemoveItemAsync(
        string buyerId,
        string productId)
    {
        await ValidateBuyerAsync(buyerId);

        if (!ObjectId.TryParse(productId, out _))
            return null;

        var cart = await _db.Carts
            .Find(x => x.BuyerId == buyerId)
            .FirstOrDefaultAsync();

        if (cart == null)
            return null;

        var item = cart.Items.FirstOrDefault(
            x => x.ProductId == productId);

        if (item == null)
            return null;

        cart.Items.Remove(item);
        cart.UpdatedAt = DateTime.UtcNow;

        await _db.Carts.ReplaceOneAsync(
            x => x.Id == cart.Id && x.BuyerId == buyerId,
            cart);

        return await MapCartAsync(cart);
    }

    // -----------------------------------------
    // BUYER VALIDATION
    // -----------------------------------------

    private async Task ValidateBuyerAsync(string buyerId)
    {
        if (!ObjectId.TryParse(buyerId, out _))
            throw new UnauthorizedAccessException(
                "Invalid buyer account.");

        var buyer = await _db.Users
            .Find(x => x.Id == buyerId && x.Role == "Buyer")
            .FirstOrDefaultAsync();

        if (buyer == null || buyer.Status != "Active")
            throw new UnauthorizedAccessException(
                "Buyer account is not active.");
    }

    // -----------------------------------------
    // CART CREATION
    // -----------------------------------------

    private async Task<Cart> GetOrCreateCartAsync(string buyerId)
    {
        var cart = await _db.Carts
            .Find(x => x.BuyerId == buyerId)
            .FirstOrDefaultAsync();

        if (cart != null)
            return cart;

        cart = new Cart
        {
            BuyerId = buyerId,
            Items = new List<CartItem>(),
            UpdatedAt = DateTime.UtcNow
        };

        await _db.Carts.InsertOneAsync(cart);

        return cart;
    }

    // -----------------------------------------
    // PRODUCT VALIDATION
    // -----------------------------------------

    private async Task<Product> GetAvailableProductAsync(
        string productId)
    {
        var product = await _db.Products
            .Find(x => x.Id == productId)
            .FirstOrDefaultAsync();

        if (product == null)
            throw new InvalidOperationException(
                "Product not found.");

        if (product.Status != "Active")
            throw new InvalidOperationException(
                "Product is not available for purchase.");

        if (product.Stock <= 0)
            throw new InvalidOperationException(
                "Product is out of stock.");

        var category = await _db.Categories
            .Find(x => x.Id == product.CategoryId)
            .FirstOrDefaultAsync();

        if (category == null || category.Status != "Active")
            throw new InvalidOperationException(
                "Product category is not available.");

        var seller = await _db.Users
            .Find(x => x.Id == product.SellerId &&
                       x.Role == "Seller")
            .FirstOrDefaultAsync();

        if (seller == null ||
            seller.Status != "Active" ||
            seller.SellerApprovalStatus != "Approved")
        {
            throw new InvalidOperationException(
                "Product seller is not approved or active.");
        }

        return product;
    }

    // -----------------------------------------
    // MAP CART RESPONSE
    // -----------------------------------------

    private async Task<CartResponseDto> MapCartAsync(Cart cart)
    {
        var response = new CartResponseDto
        {
            Id = cart.Id ?? string.Empty
        };

        if (cart.Items.Count == 0)
            return response;

        var productIds = cart.Items
            .Select(x => x.ProductId)
            .Distinct()
            .ToList();

        var products = await _db.Products
            .Find(x => productIds.Contains(x.Id))
            .ToListAsync();

        var productLookup = products.ToDictionary(
            x => x.Id ?? string.Empty);

        foreach (var item in cart.Items)
        {
            if (!productLookup.TryGetValue(
                item.ProductId, out var product))
            {
                // Product may have been removed from the database.
                continue;
            }

            response.Items.Add(new CartItemResponseDto
            {
                Id = item.ProductId,
                ProductId = product.Id ?? string.Empty,
                ProductName = product.Name,
                SKU = product.SKU,
                SellerId = product.SellerId,
                UnitPriceInPaise = product.PriceInPaise,
                Quantity = item.Quantity,
                AvailableStock = product.Stock,
                Images = product.Images
            });
        }

        return response;
    }
}