using Marketplace.Api.Data;
using Marketplace.Api.DTOs.Seller;
using Marketplace.Api.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Marketplace.Api.Services;

public class SellerService
{
    private readonly MongoDbContext _db;

    public SellerService(MongoDbContext db)
    {
        _db = db;
    }

    public async Task<SellerApplicationStatusDto?> GetApplicationStatusAsync(
        string sellerId,
        CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(sellerId, out _))
            return null;

        var seller = await _db.Users
            .Find(x => x.Id == sellerId && x.Role == "Seller")
            .FirstOrDefaultAsync(cancellationToken);

        return seller == null
            ? null
            : new SellerApplicationStatusDto(
                seller.Id ?? string.Empty,
                seller.SellerApprovalStatus);
    }

    // -----------------------------------------
    // SELLER IDENTITY
    // -----------------------------------------

    private async Task<User> GetApprovedSellerAsync(string sellerId)
    {
        if (!ObjectId.TryParse(sellerId, out _))
            throw new UnauthorizedAccessException("Invalid seller account.");

        var seller = await _db.Users
            .Find(x => x.Id == sellerId && x.Role == "Seller")
            .FirstOrDefaultAsync();

        if (seller == null || seller.Status != "Active")
            throw new UnauthorizedAccessException("Seller account is not active.");

        if (seller.SellerApprovalStatus != "Approved")
            throw new UnauthorizedAccessException(
                "Your seller account has not been approved.");

        return seller;
    }

    private async Task<User> GetSellerAsync(
        string sellerId,
        CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(sellerId, out _))
            throw new UnauthorizedAccessException("Invalid seller account.");

        var seller = await _db.Users
            .Find(x => x.Id == sellerId && x.Role == "Seller")
            .FirstOrDefaultAsync(cancellationToken);

        if (seller == null || seller.Status != "Active")
            throw new UnauthorizedAccessException("Seller account is not active.");

        return seller;
    }

    // -----------------------------------------
    // DASHBOARD
    // -----------------------------------------

    public async Task<SellerDashboardDto> GetDashboardAsync(string sellerId)
    {
        await GetApprovedSellerAsync(sellerId);

        var products = _db.Products;
        var orders = await _db.Orders
            .Find(x => x.Items.Any(i => i.SellerId == sellerId))
            .ToListAsync();

        var sellerProducts = products.Find(
            x => x.SellerId == sellerId);

        var totalProducts = await sellerProducts.CountDocumentsAsync();

        var activeProducts = await products.CountDocumentsAsync(
            x => x.SellerId == sellerId && x.Status == "Active");

        var pendingProducts = await products.CountDocumentsAsync(
            x => x.SellerId == sellerId && x.Status == "Pending");

        var outOfStockProducts = await products.CountDocumentsAsync(
            x => x.SellerId == sellerId && x.Stock == 0);

        var pendingOrders = orders.LongCount(
            x => x.OrderStatus == "Pending");

        var completedOrders = orders.LongCount(
            x => x.OrderStatus == "Completed");

        var earnings = orders
            .Where(x => x.PaymentStatus == "Paid")
            .SelectMany(x => x.Items.Where(i => i.SellerId == sellerId))
            .Sum(x => x.UnitPriceInPaise * x.Quantity);

        return new SellerDashboardDto
        {
            TotalProducts = totalProducts,
            ActiveProducts = activeProducts,
            PendingProducts = pendingProducts,
            OutOfStockProducts = outOfStockProducts,
            TotalOrders = orders.Count,
            PendingOrders = pendingOrders,
            CompletedOrders = completedOrders,
            TotalEarningsInPaise = earnings
        };
    }

    // -----------------------------------------
    // PROFILE
    // -----------------------------------------

    public async Task<SellerProfileDto> GetProfileAsync(string sellerId)
    {
        var seller = await GetSellerAsync(sellerId, CancellationToken.None);

        return MapProfile(seller);
    }

    public async Task<SellerProfileDto> SubmitProfileAsync(
        string sellerId,
        UpdateSellerProfileRequest request,
        CancellationToken cancellationToken)
    {
        var seller = await GetSellerAsync(sellerId, cancellationToken);

        if (seller.SellerApprovalStatus is not ("Pending" or "Rejected"))
            throw new InvalidOperationException(
                "A store profile can only be submitted for pending or rejected applications.");

        ApplyProfile(seller, request);
        seller.SellerApprovalStatus = "Pending";

        await _db.Users.ReplaceOneAsync(
            x => x.Id == sellerId,
            seller,
            cancellationToken: cancellationToken);

        return MapProfile(seller);
    }

    public async Task<SellerProfileDto> UpdateProfileAsync(
        string sellerId,
        UpdateSellerProfileRequest request,
        CancellationToken cancellationToken)
    {
        var seller = await GetSellerAsync(sellerId, cancellationToken);
        ApplyProfile(seller, request);

        await _db.Users.ReplaceOneAsync(
            x => x.Id == sellerId,
            seller,
            cancellationToken: cancellationToken);

        return MapProfile(seller);
    }

    private static void ApplyProfile(
        User seller,
        UpdateSellerProfileRequest request)
    {
        seller.SellerName = request.SellerName.Trim();
        seller.LegalName = request.LegalName.Trim();
        seller.Email = request.Email.Trim().ToLowerInvariant();
        seller.StoreName = request.StoreName.Trim();
        seller.StoreDescription = request.StoreDescription.Trim();
        seller.LocationAddress = request.LocationAddress.Trim();
        seller.City = request.City.Trim();
        seller.State = request.State.Trim();
        seller.PinCode = request.PinCode.Trim();
        seller.PhoneNumber = request.PhoneNumber.Trim();
        seller.GstNumber = request.GstNumber.Trim().ToUpperInvariant();
        seller.PanNumber = request.PanNumber.Trim().ToUpperInvariant();
        seller.UpdatedAt = DateTime.UtcNow;
    }

    private static SellerProfileDto MapProfile(User seller)
    {
        return new SellerProfileDto
        {
            Id = seller.Id ?? string.Empty,
            SellerName = seller.SellerName,
            LegalName = seller.LegalName,
            Email = seller.Email,
            StoreName = seller.StoreName,
            StoreDescription = seller.StoreDescription,
            LocationAddress = seller.LocationAddress,
            City = seller.City,
            State = seller.State,
            PinCode = seller.PinCode,
            PhoneNumber = seller.PhoneNumber,
            GstNumber = seller.GstNumber,
            PanNumber = seller.PanNumber,
            Status = seller.Status,
            SellerApprovalStatus = seller.SellerApprovalStatus,
            CreatedAt = seller.CreatedAt
        };
    }

    // -----------------------------------------
    // PRODUCTS
    // -----------------------------------------

    public async Task<List<SellerProductDto>> GetProductsAsync(
        string sellerId)
    {
        await GetApprovedSellerAsync(sellerId);

        var products = await _db.Products
            .Find(x => x.SellerId == sellerId)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        var categories = await _db.Categories
            .Find(FilterDefinition<Category>.Empty)
            .ToListAsync();

        var categoryNames = categories.ToDictionary(
            x => x.Id ?? string.Empty,
            x => x.Name);

        return products.Select(x => MapProduct(x, categoryNames))
            .ToList();
    }

    public async Task<SellerProductDto> CreateProductAsync(
        string sellerId,
        CreateSellerProductRequest request)
    {
        await GetApprovedSellerAsync(sellerId);

        await ValidateCategoryAsync(request.CategoryId);

        var sku = request.SKU.Trim();

        var existingSku = await _db.Products
            .Find(x => x.SKU == sku)
            .FirstOrDefaultAsync();

        if (existingSku != null)
            throw new InvalidOperationException(
                "A product with this SKU already exists.");

        var product = new Product
        {
            Name = request.Name.Trim(),
            Slug = await GenerateUniqueSlugAsync(request.Name),
            Description = request.Description.Trim(),
            SellerId = sellerId,
            CategoryId = request.CategoryId,
            SKU = sku,
            PriceInPaise = request.PriceInPaise,
            Stock = request.Stock,
            Images = CleanImages(request.Images),
            Specifications = CleanSpecifications(request.Specifications),
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        await _db.Products.InsertOneAsync(product);

        var category = await _db.Categories
            .Find(x => x.Id == product.CategoryId)
            .FirstOrDefaultAsync();

        var names = new Dictionary<string, string>
        {
            [product.CategoryId] = category?.Name ?? "Unknown category"
        };

        return MapProduct(product, names);
    }

    public async Task<SellerProductDto?> UpdateProductAsync(
        string sellerId,
        string productId,
        UpdateSellerProductRequest request)
    {
        await GetApprovedSellerAsync(sellerId);

        if (!ObjectId.TryParse(productId, out _))
            return null;

        var product = await _db.Products
            .Find(x => x.Id == productId && x.SellerId == sellerId)
            .FirstOrDefaultAsync();

        if (product == null)
            return null;

        await ValidateCategoryAsync(request.CategoryId);

        var sku = request.SKU.Trim();

        var duplicateSku = await _db.Products
            .Find(x => x.SKU == sku && x.Id != productId)
            .FirstOrDefaultAsync();

        if (duplicateSku != null)
            throw new InvalidOperationException(
                "Another product already uses this SKU.");

        product.Name = request.Name.Trim();
        product.Slug = await GenerateUniqueSlugAsync(
            request.Name, productId);
        product.Description = request.Description.Trim();
        product.CategoryId = request.CategoryId;
        product.SKU = sku;
        product.PriceInPaise = request.PriceInPaise;
        product.Stock = request.Stock;
        product.Images = CleanImages(request.Images);
        product.Specifications = CleanSpecifications(
            request.Specifications);

        // Existing approval is retained. A product pending review
        // remains pending; an active product remains active.
        await _db.Products.ReplaceOneAsync(
            x => x.Id == productId && x.SellerId == sellerId,
            product);

        var category = await _db.Categories
            .Find(x => x.Id == product.CategoryId)
            .FirstOrDefaultAsync();

        var names = new Dictionary<string, string>
        {
            [product.CategoryId] = category?.Name ?? "Unknown category"
        };

        return MapProduct(product, names);
    }

    public async Task<bool> DeleteProductAsync(
        string sellerId,
        string productId)
    {
        await GetApprovedSellerAsync(sellerId);

        if (!ObjectId.TryParse(productId, out _))
            return false;

        var product = await _db.Products
            .Find(x => x.Id == productId && x.SellerId == sellerId)
            .FirstOrDefaultAsync();

        if (product == null)
            return false;

        // Archive rather than physically delete. This preserves
        // product references in historical orders.
        product.Status = "Archived";

        await _db.Products.ReplaceOneAsync(
            x => x.Id == productId && x.SellerId == sellerId,
            product);

        return true;
    }

    // -----------------------------------------
    // INVENTORY
    // -----------------------------------------

    public async Task<bool> UpdateInventoryAsync(
        string sellerId,
        string productId,
        UpdateInventoryRequest request)
    {
        await GetApprovedSellerAsync(sellerId);

        if (!ObjectId.TryParse(productId, out _))
            return false;

        var update = Builders<Product>.Update
            .Set(x => x.Stock, request.Stock);

        var result = await _db.Products.UpdateOneAsync(
            x => x.Id == productId && x.SellerId == sellerId,
            update);

        return result.MatchedCount > 0;
    }

    // -----------------------------------------
    // ORDERS
    // -----------------------------------------

    public async Task<List<SellerOrderDto>> GetOrdersAsync(
        string sellerId)
    {
        await GetApprovedSellerAsync(sellerId);

        var orders = await _db.Orders
            .Find(x => x.Items.Any(i => i.SellerId == sellerId))
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        var buyerIds = orders
            .Select(x => x.BuyerId)
            .Distinct()
            .ToList();

        var buyers = await _db.Users
            .Find(x => buyerIds.Contains(x.Id))
            .ToListAsync();

        var buyerNames = buyers.ToDictionary(
            x => x.Id ?? string.Empty,
            x => x.FullName);

        return orders.Select(x => MapOrder(x, sellerId, buyerNames))
            .ToList();
    }

    public async Task<SellerOrderDto?> GetOrderByIdAsync(
        string sellerId,
        string orderId)
    {
        await GetApprovedSellerAsync(sellerId);

        if (!ObjectId.TryParse(orderId, out _))
            return null;

        var order = await _db.Orders
            .Find(x => x.Id == orderId &&
                       x.Items.Any(i => i.SellerId == sellerId))
            .FirstOrDefaultAsync();

        if (order == null)
            return null;

        var buyer = await _db.Users
            .Find(x => x.Id == order.BuyerId)
            .FirstOrDefaultAsync();

        var buyerNames = new Dictionary<string, string>();

        if (buyer != null)
            buyerNames[order.BuyerId] = buyer.FullName;

        return MapOrder(order, sellerId, buyerNames);
    }

    private static SellerOrderDto MapOrder(
        Order order,
        string sellerId,
        Dictionary<string, string> buyerNames)
    {
        var sellerItems = order.Items
            .Where(x => x.SellerId == sellerId)
            .ToList();

        return new SellerOrderDto
        {
            Id = order.Id ?? string.Empty,
            OrderNumber = order.OrderNumber,
            BuyerId = order.BuyerId,
            BuyerName = buyerNames.GetValueOrDefault(
                order.BuyerId, "Unknown buyer"),
            Items = sellerItems.Select(x => new SellerOrderItemDto
            {
                ProductId = x.ProductId,
                ProductName = x.ProductName,
                UnitPriceInPaise = x.UnitPriceInPaise,
                Quantity = x.Quantity
            }).ToList(),
            SellerSubtotalInPaise = sellerItems.Sum(
                x => x.UnitPriceInPaise * x.Quantity),
            PaymentStatus = order.PaymentStatus,
            OrderStatus = order.OrderStatus,
            CreatedAt = order.CreatedAt
        };
    }

    // -----------------------------------------
    // PAYOUTS / EARNINGS
    // -----------------------------------------

    public async Task<List<SellerPayoutDto>> GetPayoutsAsync(
        string sellerId)
    {
        await GetApprovedSellerAsync(sellerId);

        var orders = await _db.Orders
            .Find(x => x.PaymentStatus == "Paid" &&
                       x.Items.Any(i => i.SellerId == sellerId))
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(order =>
        {
            var earnings = order.Items
                .Where(x => x.SellerId == sellerId)
                .Sum(x => x.UnitPriceInPaise * x.Quantity);

            return new SellerPayoutDto
            {
                OrderId = order.Id ?? string.Empty,
                OrderNumber = order.OrderNumber,
                EarningsInPaise = earnings,
                PaymentStatus = order.PaymentStatus,
                OrderDate = order.CreatedAt
            };
        }).ToList();
    }

    // -----------------------------------------
    // VALIDATION AND HELPERS
    // -----------------------------------------

    private async Task ValidateCategoryAsync(string categoryId)
    {
        if (!ObjectId.TryParse(categoryId, out _))
            throw new InvalidOperationException(
                "Invalid category ID.");

        var category = await _db.Categories
            .Find(x => x.Id == categoryId && x.Status == "Active")
            .FirstOrDefaultAsync();

        if (category == null)
            throw new InvalidOperationException(
                "Active category not found.");
    }

    private async Task<string> GenerateUniqueSlugAsync(
        string name,
        string? excludeProductId = null)
    {
        var baseSlug = GenerateSlug(name);
        var slug = baseSlug;
        var suffix = 2;

        while (await _db.Products
            .Find(x => x.Slug == slug && x.Id != excludeProductId)
            .AnyAsync())
        {
            slug = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return slug;
    }

    private static string GenerateSlug(string name)
    {
        var slug = System.Text.RegularExpressions.Regex.Replace(
            name.Trim().ToLowerInvariant(),
            @"[^a-z0-9]+",
            "-");

        return slug.Trim('-');
    }

    private static List<string> CleanImages(List<string>? images)
    {
        return (images ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct()
            .ToList();
    }

    private static Dictionary<string, string> CleanSpecifications(
        Dictionary<string, string>? specifications)
    {
        return (specifications ?? new Dictionary<string, string>())
            .Where(x => !string.IsNullOrWhiteSpace(x.Key))
            .ToDictionary(
                x => x.Key.Trim(),
                x => x.Value?.Trim() ?? string.Empty,
                StringComparer.OrdinalIgnoreCase);
    }

    private static SellerProductDto MapProduct(
        Product product,
        Dictionary<string, string> categoryNames)
    {
        return new SellerProductDto
        {
            Id = product.Id ?? string.Empty,
            Name = product.Name,
            Slug = product.Slug,
            Description = product.Description,
            CategoryId = product.CategoryId,
            CategoryName = categoryNames.GetValueOrDefault(
                product.CategoryId, "Unknown category"),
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