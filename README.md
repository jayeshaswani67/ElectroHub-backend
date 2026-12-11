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

## API overview

### Public

| Method | Endpoint | Purpose |
|---|---|---|
| `POST` | `/api/auth/register` | Register an account |
| `POST` | `/api/auth/login` | Sign in and receive a token |
| `POST` | `/api/auth/forgot-password` | Request a password reset |
| `POST` | `/api/auth/reset-password` | Reset a password |
| `GET` | `/api/products` | List products; optionally filter by `categoryId` |
| `GET` | `/api/products/search` | Search and filter products |
| `GET` | `/api/products/{slug}` | Get a product by slug |
| `GET` | `/api/categories` | List public categories |
| `GET` | `/api/products/{productId}/reviews` | List reviews for a product |

### Buyer (JWT required, Buyer role)

| Method | Endpoint | Purpose |
|---|---|---|
| `GET` | `/api/cart` | View the cart |
| `POST` | `/api/cart/items` | Add an item |
| `PATCH` | `/api/cart/items/{id}` | Update an item quantity |
| `DELETE` | `/api/cart/items/{id}` | Remove an item |
| `POST` | `/api/orders/checkout` | Place an order |
| `GET` | `/api/orders` | List the buyer's orders |
| `GET` | `/api/orders/{id}` | View an order |
| `PATCH` | `/api/orders/{id}/cancel` | Cancel an order |
| `POST` | `/api/reviews` | Create a review |

### Seller (JWT required, Seller role)

Seller endpoints are under `/api/seller`: application status, dashboard, profile, products, inventory, orders, and payouts.

### Admin (JWT required, Admin role)

Admin endpoints are under `/api/admin`: dashboard, seller applications and approvals, categories, products, and orders.

For request and response schemas, use Swagger UI while the app is running in Development.

## Security

Send authenticated requests with the header:

```http
Authorization: Bearer <JWT>
```

Keep `.env` and local configuration files containing secrets out of source control. If a secret has already been pushed, rotate it.