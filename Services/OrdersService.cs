
using Marketplace.Api.Data;
using Marketplace.Api.DTOs.Orders;
using Marketplace.Api.Models;
using MongoDB.Driver;

namespace Marketplace.Api.Services;

public class OrderService
{
    private readonly MongoDbContext _context;

    public OrderService(MongoDbContext context)
    {
        _context = context;
    }

    // BUYER: Checkout
    public async Task<OrderResponseDto> CheckoutAsync(
        string buyerId,
        CheckoutRequestDto request)
    {
        var cart = await _context.Carts
            .Find(x => x.BuyerId == buyerId)
            .FirstOrDefaultAsync();

        if (cart == null || cart.Items.Count == 0)
            throw new InvalidOperationException("Your cart is empty.");

        var orderItems = new List<OrderItem>();
        var reservedProducts = new List<(Product Product, int Quantity)>();
        long total = 0;

        try
        {
            foreach (var cartItem in cart.Items)
            {
                if (cartItem.Quantity <= 0)
                    throw new InvalidOperationException(
                        "Invalid cart quantity.");

                var product = await _context.Products
                    .Find(x => x.Id == cartItem.ProductId)
                    .FirstOrDefaultAsync();

                if (product == null || product.Status != "Active")
                    throw new InvalidOperationException(
                        "A product in your cart is no longer available.");

                var seller = await _context.Users
                    .Find(x => x.Id == product.SellerId)
                    .FirstOrDefaultAsync();

                if (seller == null ||
                    seller.Status != "Active" ||
                    seller.SellerApprovalStatus != "Approved")
                {
                    throw new InvalidOperationException(
                        $"Seller for '{product.Name}' is unavailable.");
                }

                var category = await _context.Categories
                    .Find(x => x.Id == product.CategoryId)
                    .FirstOrDefaultAsync();

                if (category == null || category.Status != "Active")
                    throw new InvalidOperationException(
                        $"Category for '{product.Name}' is unavailable.");

                // Atomic inventory reservation
                var stockFilter = Builders<Product>.Filter.And(
                    Builders<Product>.Filter.Eq(x => x.Id, product.Id),
                    Builders<Product>.Filter.Gte(x => x.Stock, cartItem.Quantity),
                    Builders<Product>.Filter.Eq(x => x.Status, "Active"));

                var stockUpdate = Builders<Product>.Update
                    .Inc(x => x.Stock, -cartItem.Quantity);

                var stockResult = await _context.Products.UpdateOneAsync(
                    stockFilter,
                    stockUpdate);

                if (stockResult.ModifiedCount == 0)
                    throw new InvalidOperationException(
                        $"Insufficient stock for '{product.Name}'.");

                reservedProducts.Add((product, cartItem.Quantity));

                var subtotal = checked(
                    product.PriceInPaise * cartItem.Quantity);

                total = checked(total + subtotal);

                orderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    SellerId = product.SellerId,
                    ProductName = product.Name,
                    UnitPriceInPaise = product.PriceInPaise,
                    Quantity = cartItem.Quantity
                });
            }

            var order = new Order
            {
                OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
                BuyerId = buyerId,
                Items = orderItems,
                TotalAmountInPaise = total,
                PaymentStatus = "Pending",
                OrderStatus = "Pending",
                ShippingAddress = request.ShippingAddress?.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await _context.Orders.InsertOneAsync(order);

            // Clear cart only after the order is inserted
            await _context.Carts.DeleteOneAsync(x => x.BuyerId == buyerId);

            return MapToDto(order);
        }
        catch
        {
            // Restore inventory if checkout fails before completion
            foreach (var reservation in reservedProducts)
            {
                await _context.Products.UpdateOneAsync(
                    x => x.Id == reservation.Product.Id,
                    Builders<Product>.Update.Inc(
                        x => x.Stock, reservation.Quantity));
            }

            throw;
        }
    }

    // BUYER: Get own orders
    public async Task<List<OrderResponseDto>> GetBuyerOrdersAsync(
        string buyerId)
    {
        var orders = await _context.Orders
            .Find(x => x.BuyerId == buyerId)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto).ToList();
    }

    // BUYER: Get own order details
    public async Task<OrderResponseDto?> GetBuyerOrderByIdAsync(
        string buyerId,
        string orderId)
    {
        var order = await _context.Orders
            .Find(x => x.Id == orderId && x.BuyerId == buyerId)
            .FirstOrDefaultAsync();

        return order == null ? null : MapToDto(order);
    }

    // BUYER: Cancel order
    public async Task<bool> CancelBuyerOrderAsync(
        string buyerId,
        string orderId)
    {
        var order = await _context.Orders
            .Find(x => x.Id == orderId && x.BuyerId == buyerId)
            .FirstOrDefaultAsync();

        if (order == null)
            return false;

        if (order.OrderStatus != "Pending" ||
            order.PaymentStatus != "Pending")
        {
            throw new InvalidOperationException(
                "Only unpaid pending orders can be cancelled.");
        }

        var filter = Builders<Order>.Filter.And(
            Builders<Order>.Filter.Eq(x => x.Id, orderId),
            Builders<Order>.Filter.Eq(x => x.BuyerId, buyerId),
            Builders<Order>.Filter.Eq(x => x.OrderStatus, "Pending"),
            Builders<Order>.Filter.Eq(x => x.PaymentStatus, "Pending"));

        var update = Builders<Order>.Update
            .Set(x => x.OrderStatus, "Cancelled");

        var result = await _context.Orders.UpdateOneAsync(
            filter, update);

        if (result.ModifiedCount == 0)
            throw new InvalidOperationException(
                "The order could not be cancelled.");

        // Restore inventory
        foreach (var item in order.Items)
        {
            await _context.Products.UpdateOneAsync(
                x => x.Id == item.ProductId,
                Builders<Product>.Update.Inc(
                    x => x.Stock, item.Quantity));
        }

        return true;
    }

    // SELLER: Get only orders containing this seller's products
    public async Task<List<OrderResponseDto>> GetSellerOrdersAsync(
        string sellerId)
    {
        var filter = Builders<Order>.Filter
            .ElemMatch(x => x.Items, i => i.SellerId == sellerId);

        var orders = await _context.Orders
            .Find(filter)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        return orders.Select(order =>
        {
            var sellerItems = order.Items
                .Where(x => x.SellerId == sellerId)
                .ToList();

            var sellerOrder = new Order
            {
                Id = order.Id,
                OrderNumber = order.OrderNumber,
                BuyerId = order.BuyerId,
                Items = sellerItems,
                TotalAmountInPaise = sellerItems.Sum(
                    x => x.UnitPriceInPaise * x.Quantity),
                PaymentStatus = order.PaymentStatus,
                OrderStatus = order.OrderStatus,
                ShippingAddress = order.ShippingAddress,
                CreatedAt = order.CreatedAt
            };

            return MapToDto(sellerOrder);
        }).ToList();
    }

    // SELLER: Get a single order containing their products
    public async Task<OrderResponseDto?> GetSellerOrderByIdAsync(
        string sellerId,
        string orderId)
    {
        var order = await _context.Orders
            .Find(x => x.Id == orderId)
            .FirstOrDefaultAsync();

        if (order == null)
            return null;

        var sellerItems = order.Items
            .Where(x => x.SellerId == sellerId)
            .ToList();

        if (sellerItems.Count == 0)
            return null;

        var sellerOrder = new Order
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            BuyerId = order.BuyerId,
            Items = sellerItems,
            TotalAmountInPaise = sellerItems.Sum(
                x => x.UnitPriceInPaise * x.Quantity),
            PaymentStatus = order.PaymentStatus,
            OrderStatus = order.OrderStatus,
            ShippingAddress = order.ShippingAddress,
            CreatedAt = order.CreatedAt
        };

        return MapToDto(sellerOrder);
    }

    // ADMIN: Get all orders
    public async Task<List<OrderResponseDto>> GetAllOrdersAsync()
    {
        var orders = await _context.Orders
            .Find(_ => true)
            .SortByDescending(x => x.CreatedAt)
            .ToListAsync();

        var result = new List<OrderResponseDto>();

        foreach (var order in orders)
        {
            var buyer = await _context.Users
                .Find(x => x.Id == order.BuyerId)
                .FirstOrDefaultAsync();

            var dto = MapToDto(order);
            dto.BuyerName = buyer?.FullName ?? "Unknown buyer";

            result.Add(dto);
        }

        return result;
    }

    // ADMIN: Get order details
    public async Task<OrderResponseDto?> GetAdminOrderByIdAsync(
        string orderId)
    {
        var order = await _context.Orders
            .Find(x => x.Id == orderId)
            .FirstOrDefaultAsync();

        if (order == null)
            return null;

        var buyer = await _context.Users
            .Find(x => x.Id == order.BuyerId)
            .FirstOrDefaultAsync();

        var dto = MapToDto(order);
        dto.BuyerName = buyer?.FullName ?? "Unknown buyer";

        return dto;
    }

    // Mapping
    private static OrderResponseDto MapToDto(Order order)
    {
        return new OrderResponseDto
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            BuyerId = order.BuyerId,
            Items = order.Items.Select(item => new OrderItemResponseDto
            {
                ProductId = item.ProductId,
                SellerId = item.SellerId,
                ProductName = item.ProductName,
                UnitPriceInPaise = item.UnitPriceInPaise,
                Quantity = item.Quantity,
                SubtotalInPaise = item.UnitPriceInPaise * item.Quantity
            }).ToList(),
            TotalAmountInPaise = order.TotalAmountInPaise,
            PaymentStatus = order.PaymentStatus,
            OrderStatus = order.OrderStatus,
            ShippingAddress = order.ShippingAddress,
            CreatedAt = order.CreatedAt
        };
    }
}
