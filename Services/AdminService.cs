using Marketplace.Api.Data;
using Marketplace.Api.DTOs.Admin;
using Marketplace.Api.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Marketplace.Api.Services;

public class AdminService
{
    private readonly MongoDbContext _db;

    public AdminService(MongoDbContext db)
    {
        _db = db;
    }

    // -----------------------------------------
    // DASHBOARD
    // -----------------------------------------

    public async Task<AdminDashboardDto> GetDashboardAsync()
    {
        var users = _db.Users;
        var products = _db.Products;
        var orders = _db.Orders;
        var categories = _db.Categories;

        var totalUsers = await users.CountDocumentsAsync(
            FilterDefinition<User>.Empty);

        var totalSellers = await users.CountDocumentsAsync(
            x => x.Role == "Seller");

        var pendingSellers = await users.CountDocumentsAsync(
            x => x.Role == "Seller" &&
                 x.SellerApprovalStatus == "Pending");

        var totalProducts = await products.CountDocumentsAsync(
            FilterDefinition<Product>.Empty);

        var pendingProducts = await products.CountDocumentsAsync(
            x => x.Status == "Pending");

        var totalOrders = await orders.CountDocumentsAsync(
            FilterDefinition<Order>.Empty);

        var totalCategories = await categories.CountDocumentsAsync(
            FilterDefinition<Category>.Empty);

        // Revenue from orders whose payment is completed.
        var paidOrders = await orders
            .Find(x => x.PaymentStatus == "Paid")
            .ToListAsync();

        var revenue = paidOrders.Sum(x => x.TotalAmountInPaise);

        return new AdminDashboardDto
        {
            TotalUsers = totalUsers,
            TotalSellers = totalSellers,
            PendingSellers = pendingSellers,
            TotalProducts = totalProducts,
            PendingProducts = pendingProducts,
            TotalOrders = totalOrders,
            TotalCategories = totalCategories,
            TotalRevenueInPaise = revenue
        };
    }

    // -----------------------------------------
    // SELLERS
    // -----------------------------------------

    public async Task<List<AdminSellerDto>> GetSellersAsync(
        string? status,
        CancellationToken cancellationToken)
    {
        var filter = status == null
            ? Builders<User>.Filter.Eq(x => x.Role, "Seller")
            : Builders<User>.Filter.And(
                Builders<User>.Filter.Eq(x => x.Role, "Seller"),
                Builders<User>.Filter.Eq(
                    x => x.SellerApprovalStatus,
                    status));

        var sellers = await _db.Users
            .Find(filter)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return sellers.Select(MapSeller).ToList();
    }

    public async Task<AdminSellerDto?> GetSellerByIdAsync(
        string id,
        CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(id, out _))
            return null;

        var seller = await _db.Users.Find(
            x => x.Id == id && x.Role == "Seller"
        ).FirstOrDefaultAsync(cancellationToken);

        return seller == null ? null : MapSeller(seller);
    }

    public async Task<AdminSellerDto?> UpdateSellerApprovalAsync(
        string id,
        string approvalStatus,
        CancellationToken cancellationToken)
    {
        if (approvalStatus is not ("Approved" or "Rejected"))
        {
            throw new InvalidOperationException(
                "Seller approval status must be Approved or Rejected.");
        }

        if (!ObjectId.TryParse(id, out _))
            return null;

        var update = Builders<User>.Update
            .Set(x => x.SellerApprovalStatus, approvalStatus)
            .Set(x => x.UpdatedAt, DateTime.UtcNow);

        var result = await _db.Users.UpdateOneAsync(
            x => x.Id == id && x.Role == "Seller",
            update,
            cancellationToken: cancellationToken);

        return result.MatchedCount == 0
            ? null
            : await GetSellerByIdAsync(id, cancellationToken);
    }

    private static AdminSellerDto MapSeller(User seller)
    {
        return new AdminSellerDto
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
    // CATEGORIES
    // -----------------------------------------

    public async Task<List<AdminCategoryDto>> GetCategoriesAsync()
    {
        var categories = await _db.Categories
            .Find(FilterDefinition<Category>.Empty)
            .SortBy(x => x.Name)
            .ToListAsync();

        return categories.Select(MapCategory).ToList();
    }

    public async Task<AdminCategoryDto?> GetCategoryByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            return null; 

        var category = await _db.Categories
            .Find(x => x.Id == id)
            .FirstOrDefaultAsync();

        return category == null ? null : MapCategory(category);
    }

    public async Task<AdminCategoryDto> CreateCategoryAsync(
        CreateCategoryRequest request)
    {
        var name = request.Name.Trim();
        var slug = GenerateSlug(name);

        var duplicate = await _db.Categories
            .Find(x => x.Slug == slug)
            .FirstOrDefaultAsync();

        if (duplicate != null)
            throw new InvalidOperationException(
                "A category with this name already exists.");

        await ValidateParentCategoryAsync(
            request.ParentCategoryId, null);

        var category = new Category
        {
            Name = name,
            Slug = slug,
            Description = request.Description.Trim(),
            ParentCategoryId = string.IsNullOrWhiteSpace(
                request.ParentCategoryId)
                ? null
                : request.ParentCategoryId,
            Specifications = CleanSpecifications(
                request.Specifications),
            Status = request.Status,
            CreatedAt = DateTime.UtcNow
        };

        await _db.Categories.InsertOneAsync(category);

        return MapCategory(category);
    }

    public async Task<AdminCategoryDto?> UpdateCategoryAsync(
        string id,
        UpdateCategoryRequest request)
    {
        if (!ObjectId.TryParse(id, out _))
            return null;

        var category = await _db.Categories
            .Find(x => x.Id == id)
            .FirstOrDefaultAsync();

        if (category == null)
            return null;

        var name = request.Name.Trim();
        var slug = GenerateSlug(name);

        var duplicate = await _db.Categories
            .Find(x => x.Slug == slug && x.Id != id)
            .FirstOrDefaultAsync();

        if (duplicate != null)
            throw new InvalidOperationException(
                "Another category with this name already exists.");

        await ValidateParentCategoryAsync(
            request.ParentCategoryId, id);

        category.Name = name;
        category.Slug = slug;
        category.Description = request.Description.Trim();
        category.ParentCategoryId = string.IsNullOrWhiteSpace(
            request.ParentCategoryId)
            ? null
            : request.ParentCategoryId;
        category.Specifications = CleanSpecifications(
            request.Specifications);
        category.Status = request.Status;

        await _db.Categories.ReplaceOneAsync(
            x => x.Id == id, category);

        return MapCategory(category);
    }

    public async Task<bool> DeleteCategoryAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            return false;

        var category = await _db.Categories
            .Find(x => x.Id == id)
            .FirstOrDefaultAsync();

        if (category == null)
            return false;

        // Prevent deleting categories that still have child categories.
        var hasChildren = await _db.Categories
            .Find(x => x.ParentCategoryId == id)
            .AnyAsync();

        if (hasChildren)
            throw new InvalidOperationException(
                "Delete or reassign child categories first.");

        // Prevent deleting categories that still contain products.
        var hasProducts = await _db.Products
            .Find(x => x.CategoryId == id)
            .AnyAsync();

        if (hasProducts)
            throw new InvalidOperationException(
                "This category contains products. Reassign them first.");

        await _db.Categories.DeleteOneAsync(x => x.Id == id);

        return true;
    }

    private async Task ValidateParentCategoryAsync(
        string? parentCategoryId,
        string? currentCategoryId)
    {
        if (string.IsNullOrWhiteSpace(parentCategoryId))
            return;

        if (!ObjectId.TryParse(parentCategoryId, out _))
            throw new InvalidOperationException(
                "Invalid parent category ID.");

        if (parentCategoryId == currentCategoryId)
            throw new InvalidOperationException(
                "A category cannot be its own parent.");

        var parent = await _db.Categories
            .Find(x => x.Id == parentCategoryId)
            .FirstOrDefaultAsync();

        if (parent == null)
            throw new InvalidOperationException(
                "Parent category does not exist.");

        // Avoid creating a circular category hierarchy.
        var descendants = new HashSet<string>();
        var queue = new Queue<string>();

        if (currentCategoryId != null)
            queue.Enqueue(currentCategoryId);

        while (queue.Count > 0)
        {
            var parentId = queue.Dequeue();

            var children = await _db.Categories
                .Find(x => x.ParentCategoryId == parentId)
                .ToListAsync();

            foreach (var child in children)
            {
                if (child.Id != null && descendants.Add(child.Id))
                    queue.Enqueue(child.Id);
            }
        }

        if (descendants.Contains(parentCategoryId))
            throw new InvalidOperationException(
                "This parent category would create a circular hierarchy.");
    }

    private static List<string> CleanSpecifications(
        List<string>? specifications)
    {
        return (specifications ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static AdminCategoryDto MapCategory(Category category)
    {
        return new AdminCategoryDto
        {
            Id = category.Id ?? string.Empty,
            Name = category.Name,
            Slug = category.Slug,
            Description = category.Description,
            ParentCategoryId = category.ParentCategoryId,
            Specifications = category.Specifications,
            Status = category.Status,
            CreatedAt = category.CreatedAt
        };
    }

    private static string GenerateSlug(string name)
    {
        var slug = name.Trim().ToLowerInvariant();

        slug = System.Text.RegularExpressions.Regex.Replace(
            slug, @"[^a-z0-9]+", "-");

        return slug.Trim('-');
    }

    // -----------------------------------------
    // PRODUCTS
    // -----------------------------------------

    public async Task<List<AdminProductDto>> GetProductsAsync()
    {
        var products = await _db.Products
            .Find(FilterDefinition<Product>.Empty)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        var sellers = await _db.Users
            .Find(x => x.Role == "Seller")
            .ToListAsync();

        var categories = await _db.Categories
            .Find(FilterDefinition<Category>.Empty)
            .ToListAsync();

        var sellerNames = sellers.ToDictionary(
            x => x.Id ?? string.Empty,
            x => x.FullName);

        var categoryNames = categories.ToDictionary(
            x => x.Id ?? string.Empty,
            x => x.Name);

        return products.Select(product => new AdminProductDto
        {
            Id = product.Id ?? string.Empty,
            Name = product.Name,
            Slug = product.Slug,
            SKU = product.SKU,
            SellerId = product.SellerId,
            SellerName = sellerNames.GetValueOrDefault(
                product.SellerId, "Unknown seller"),
            CategoryId = product.CategoryId,
            CategoryName = categoryNames.GetValueOrDefault(
                product.CategoryId, "Unknown category"),
            PriceInPaise = product.PriceInPaise,
            Stock = product.Stock,
            Status = product.Status,
            CreatedAt = product.CreatedAt
        }).ToList();
    }

    // -----------------------------------------
    // ORDERS
    // -----------------------------------------

    public async Task<List<AdminOrderDto>> GetOrdersAsync()
    {
        var orders = await _db.Orders
            .Find(FilterDefinition<Order>.Empty)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        var buyers = await _db.Users
            .Find(x => x.Role == "Buyer")
            .ToListAsync();

        var buyerNames = buyers.ToDictionary(
            x => x.Id ?? string.Empty,
            x => x.FullName);

        return orders.Select(order => MapOrder(order, buyerNames))
            .ToList();
    }

    public async Task<AdminOrderDto?> GetOrderByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _))
            return null;

        var order = await _db.Orders
            .Find(x => x.Id == id)
            .FirstOrDefaultAsync();

        if (order == null)
            return null;

        var buyer = await _db.Users
            .Find(x => x.Id == order.BuyerId)
            .FirstOrDefaultAsync();

        var buyerNames = new Dictionary<string, string>();

        if (buyer != null)
            buyerNames[order.BuyerId] = buyer.FullName;

        return MapOrder(order, buyerNames);
    }

    private static AdminOrderDto MapOrder(
        Order order,
        Dictionary<string, string> buyerNames)
    {
        return new AdminOrderDto
        {
            Id = order.Id ?? string.Empty,
            OrderNumber = order.OrderNumber,
            BuyerId = order.BuyerId,
            BuyerName = buyerNames.GetValueOrDefault(
                order.BuyerId, "Unknown buyer"),
            Items = order.Items.Select(item => new AdminOrderItemDto
            {
                ProductId = item.ProductId,
                SellerId = item.SellerId,
                ProductName = item.ProductName,
                UnitPriceInPaise = item.UnitPriceInPaise,
                Quantity = item.Quantity
            }).ToList(),
            TotalAmountInPaise = order.TotalAmountInPaise,
            PaymentStatus = order.PaymentStatus,
            OrderStatus = order.OrderStatus,
            CreatedAt = order.CreatedAt
        };
    }
}