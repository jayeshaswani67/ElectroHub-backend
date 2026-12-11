# ElectroHub Backend

ASP.NET Core Web API for an electronics marketplace. It provides buyer, seller, and admin APIs, with MongoDB for persistence and JWT bearer tokens for authentication.

## Features

- Account registration, login, and password reset
- Product listing, search, and category browsing
- Buyer carts, checkout, orders, and product reviews
- Seller profiles, product and inventory management, orders, and payouts
- Admin tools for seller approvals, categories, products, and orders
- Swagger/OpenAPI documentation in Development

## Requirements

- .NET 10 SDK
- MongoDB instance

## Configuration

Configure MongoDB and JWT settings before running the API. Use environment variables or a local, untracked `appsettings.Development.json`; do not commit credentials.

| Setting | Environment variable |
|---|---|
| MongoDB connection string | `MongoDb__ConnectionString` |
| MongoDB database name | `MongoDb__DatabaseName` |
| JWT issuer | `Jwt__Issuer` |
| JWT audience | `Jwt__Audience` |
| JWT signing secret | `Jwt__Secret` |


## Run locally

From the directory containing `Marketplace.Api.csproj`:

```powershell
dotnet restore
dotnet run
```

The configured local URLs are:

- HTTP: `http://localhost:5239`
- HTTPS: `https://localhost:7246`

When running in Development, Swagger UI is available at `/swagger`.


### Seller (JWT required, Seller role)

Seller endpoints are under `/api/seller`: application status, dashboard, profile, products, inventory, orders, and payouts.

### Admin (JWT required, Admin role)

Admin endpoints are under `/api/admin`: dashboard, seller applications and approvals, categories, products, and orders.

For request and response schemas, use Swagger UI while the app is running in Development.



