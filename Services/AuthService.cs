
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Marketplace.Api.Data;
using Marketplace.Api.DTOs.Auth;
using Marketplace.Api.Models;
using Marketplace.Api.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;

namespace Marketplace.Api.Services;

public class AuthService
{
    private readonly MongoDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtSettings _jwtSettings;
    private readonly IMongoCollection<User> _users;

    public AuthService(
        MongoDbContext db,
        IPasswordHasher<User> passwordHasher,
        IOptions<JwtSettings> jwtOptions)
    {
        _db = db;
        _users = db.Users;
        _passwordHasher = passwordHasher;
        _jwtSettings = jwtOptions.Value;
    }

    // REGISTER
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var role = request.Role.Trim();

        if (role is not ("Buyer" or "Seller"))
        {
            throw new InvalidOperationException(
                "Only Buyer and Seller registration is allowed.");
        }

        var existingUser = await _users
            .Find(x => x.Email == email)
            .FirstOrDefaultAsync();

        if (existingUser != null)
        {
            throw new InvalidOperationException(
                "An account with this email already exists.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Role = role,
            Status = "Active",
            SellerApprovalStatus = role == "Seller"
                ? "Pending"
                : "NotApplicable",
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        await _users.InsertOneAsync(user);

        var token = GenerateJwtToken(user);

        return new AuthResponse
        {
            Message = "Registration successful.",
            AccessToken = token,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            SellerApprovalStatus = user.SellerApprovalStatus
        };
    }


    // LOGIN
    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _users
            .Find(x => x.Email == email)
            .FirstOrDefaultAsync();

        if (user == null)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        if (user.Status != "Active")
        {
            throw new UnauthorizedAccessException(
                "Your account is not active.");
        }

        var passwordResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        // Upgrade older password hashes when needed.
        if (passwordResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password);

            await _users.ReplaceOneAsync(x => x.Id == user.Id, user);
        }

        return new AuthResponse
        {
            Message = "Login successful.",
            AccessToken = GenerateJwtToken(user),
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            SellerApprovalStatus = user.SellerApprovalStatus
        };
    }

    // FORGOT PASSWORD
    public async Task<AuthResponse> ForgotPasswordAsync(
        ForgotPasswordRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _users
            .Find(x => x.Email == email)
            .FirstOrDefaultAsync();

        // Return the same public response whether the email exists or not.
        var response = new AuthResponse
        {
            Message = "If an account exists, password reset instructions will be sent."
        };

        if (user == null)
        {
            return response;
        }

        // Generate a cryptographically secure reset token.
        var tokenBytes = RandomNumberGenerator.GetBytes(32);
        var resetToken = Convert.ToBase64String(tokenBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        // Store only its SHA-256 hash in MongoDB.
        user.PasswordResetTokenHash = HashToken(resetToken);
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddMinutes(15);
        user.UpdatedAt = DateTime.UtcNow;

        await _users.ReplaceOneAsync(x => x.Id == user.Id, user);

        // Returned for local development/testing only.
        // Production must deliver this token through an email provider.
        response.DevelopmentResetToken = resetToken;

        return response;
    }

    // RESET PASSWORD
    public async Task<AuthResponse> ResetPasswordAsync(
        ResetPasswordRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _users
            .Find(x => x.Email == email)
            .FirstOrDefaultAsync();

        if (user == null ||
            string.IsNullOrWhiteSpace(user.PasswordResetTokenHash) ||
            user.PasswordResetTokenExpiry == null ||
            user.PasswordResetTokenExpiry <= DateTime.UtcNow)
        {
            throw new InvalidOperationException(
                "Invalid or expired password reset token.");
        }

        var submittedTokenHash = HashToken(request.Token);

        var storedHash = Convert.FromHexString(
            user.PasswordResetTokenHash);

        var submittedHash = Convert.FromHexString(
            submittedTokenHash);

        if (!CryptographicOperations.FixedTimeEquals(
            storedHash,
            submittedHash))
        {
            throw new InvalidOperationException(
                "Invalid or expired password reset token.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.NewPassword);

        // A reset token can be used only once.
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenExpiry = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _users.ReplaceOneAsync(x => x.Id == user.Id, user);

        return new AuthResponse
        {
            Message = "Password has been reset successfully."
        };
    }

    // GENERATE JWT
    private string GenerateJwtToken(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id ?? string.Empty),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSettings.Secret));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(
                _jwtSettings.ExpiryMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // HASH RESET TOKEN
    private static string HashToken(string token)
    {
        var hash = SHA256.HashData(
            Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(hash);
    }
}
