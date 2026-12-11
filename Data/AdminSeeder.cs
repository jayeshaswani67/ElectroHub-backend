
using Marketplace.Api.Data;
using Marketplace.Api.Models;
using Microsoft.AspNetCore.Identity;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Marketplace.Api.Seeders;

public static class AdminSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<MongoDbContext>();

        var passwordHasher = new PasswordHasher<User>();

        var email = configuration["AdminSeed:Email"];
        var password = configuration["AdminSeed:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "AdminSeed Email or Password is missing.");
        }

        email = email.Trim().ToLowerInvariant();

        var existingAdmin = await db.Users
            .Find(u => u.Email.ToLower() == email)
            .FirstOrDefaultAsync();

        if (existingAdmin != null)
        {
            Console.WriteLine("Admin already exists. Seeder skipped.");
            return;
        }

        var admin = new User
        {
            Id = ObjectId.GenerateNewId().ToString(),
            FullName = "System Administrator",
            Email = email,
            Role = "Admin",
            Status = "Active",
            SellerApprovalStatus = "NotApplicable"
        };

        // Generate the correct ASP.NET Identity password hash.
        admin.PasswordHash = passwordHasher.HashPassword(
            admin,
            password
        );

        await db.Users.InsertOneAsync(admin);

        Console.WriteLine("Admin account seeded successfully.");
    }
}
