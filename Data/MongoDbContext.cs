
using MongoDB.Driver;
using Marketplace.Api.Models;

namespace Marketplace.Api.Data;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IConfiguration configuration)
    {
        var connectionString =
            configuration["MongoDb:ConnectionString"]
            ?? throw new InvalidOperationException("MongoDB connection string missing.");

        var databaseName =
            configuration["MongoDb:DatabaseName"]
            ?? throw new InvalidOperationException("MongoDB database name missing.");

        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);
    }

    public IMongoCollection<User> Users =>
        _database.GetCollection<User>("users");

    public IMongoCollection<Category> Categories =>
        _database.GetCollection<Category>("categories");

    public IMongoCollection<Product> Products =>
        _database.GetCollection<Product>("products");

    public IMongoCollection<Cart> Carts =>
        _database.GetCollection<Cart>("carts");

    public IMongoCollection<Order> Orders =>
        _database.GetCollection<Order>("orders");

    public IMongoCollection<Review> Reviews =>
        _database.GetCollection<Review>("reviews");
}
