
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi;
using Microsoft.IdentityModel.Tokens;
using Marketplace.Api.Data;
using Marketplace.Api.Settings;
using Marketplace.Api.Services;
using Marketplace.Api.Seeders;
using Marketplace.Api.Models;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = JwtBearerDefaults.AuthenticationScheme,
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token without the 'Bearer ' prefix."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] =
            new List<string>()
    });
});

// MongoDB
builder.Services.AddSingleton<MongoDbContext>();

// JWT settings
var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT configuration missing.");

var jwtSecret = builder.Configuration["JWT_SECRET"]
    ?? Environment.GetEnvironmentVariable("Jwt__Secret")
    ?? ReadDotEnvJwtSecret(builder.Environment.ContentRootPath)
    ?? jwtSettings.Secret;

if (string.IsNullOrWhiteSpace(jwtSecret))
{
    throw new InvalidOperationException("JWT secret is not configured.");
}

jwtSettings.Secret = jwtSecret;

if (Encoding.UTF8.GetByteCount(jwtSettings.Secret) < 32)
{
    throw new InvalidOperationException(
        "JWT secret must be at least 32 bytes long.");
}

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<JwtSettings>(options =>
    options.Secret = jwtSettings.Secret);

// Password hashing
builder.Services.AddScoped<
    Microsoft.AspNetCore.Identity.IPasswordHasher<Marketplace.Api.Models.User>,
    Microsoft.AspNetCore.Identity.PasswordHasher<Marketplace.Api.Models.User>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<SellerService>();


// JWT authentication
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.Secret)),

            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// Role-based authorization
builder.Services.AddAuthorization();

// Frontend CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontends", policy =>
    {
        var origins = builder.Configuration
            .GetSection("AllowedOrigins")
            .Get<string[]>() ?? new[] { "http://localhost:3000","http://localhost:5173" };

        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

await AdminSeeder.SeedAsync(app.Services, app.Configuration);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontends");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

static string? ReadDotEnvJwtSecret(string contentRootPath)
{
    var dotenvPath = Path.Combine(contentRootPath, ".env");
    if (!File.Exists(dotenvPath))
    {
        return null;
    }

    foreach (var line in File.ReadLines(dotenvPath))
    {
        var trimmedLine = line.Trim();
        if (trimmedLine.Length == 0 || trimmedLine.StartsWith('#'))
        {
            continue;
        }

        var separatorIndex = trimmedLine.IndexOf('=');
        if (separatorIndex < 0 ||
            !string.Equals(
                trimmedLine[..separatorIndex].Trim(),
                "JWT_SECRET",
                StringComparison.Ordinal))
        {
            continue;
        }

        var value = trimmedLine[(separatorIndex + 1)..].Trim();
        if (value.Length >= 2 &&
            value[0] == value[^1] &&
            (value[0] == '"' || value[0] == '\''))
        {
            value = value[1..^1];
        }

        return value;
    }

    return null;
}
