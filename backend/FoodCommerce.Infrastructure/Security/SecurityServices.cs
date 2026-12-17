using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FoodCommerce.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "https://api.jaadipickles.com";

    public string Audience { get; set; } = "jaadi-pickles-web";

    /// <summary>HMAC-SHA256 signing key (base64, at least 32 bytes). Supplied via secrets, never source control.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromMinutes(15);

    public byte[] GetSigningKeyBytes()
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(SigningKey);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be base64-encoded.", ex);
        }

        return bytes.Length >= 32
            ? bytes
            : throw new InvalidOperationException("Jwt:SigningKey must be at least 256 bits.");
    }
}

public sealed class PasswordHashingOptions
{
    public const string SectionName = "PasswordHashing";

    /// <summary>PBKDF2-HMAC-SHA512 iterations. OWASP (2023+) recommends at least 210,000.</summary>
    public int Iterations { get; set; } = 210_000;
}

/// <summary>
/// PBKDF2-HMAC-SHA512 with per-password random salt, via ASP.NET Core Identity's versioned hash
/// format. Raising <see cref="PasswordHashingOptions.Iterations"/> transparently upgrades hashes on next sign-in.
/// </summary>
internal sealed class Pbkdf2PasswordHasher : Application.Common.IPasswordHasher
{
    private readonly PasswordHasher<User> _inner;
    private readonly Lazy<string> _dummyHash;

    public Pbkdf2PasswordHasher(IOptions<PasswordHashingOptions> options)
    {
        _inner = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
            IterationCount = options.Value.Iterations,
        }));
        _dummyHash = new Lazy<string>(() => _inner.HashPassword(null!, Convert.ToBase64String(RandomNumberGenerator.GetBytes(16))));
    }

    public string Hash(string password) => _inner.HashPassword(null!, password);

    public PasswordCheck Verify(string passwordHash, string providedPassword) =>
        _inner.VerifyHashedPassword(null!, passwordHash, providedPassword) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
            _ => PasswordCheck.Failed,
        };

    public void PerformDummyVerification(string providedPassword) =>
        _inner.VerifyHashedPassword(null!, _dummyHash.Value, providedPassword);
}

internal sealed class SecureTokenService : ISecureTokenService
{
    public string GenerateToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48));

    public string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

internal sealed class JwtAccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider timeProvider) : IAccessTokenIssuer
{
    private readonly JwtOptions _options = options.Value;
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken Issue(User user, IReadOnlyCollection<string> roles)
    {
        var now = timeProvider.GetUtcNow();
        var expires = now.Add(_options.AccessTokenLifetime);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new("email_verified", user.EmailConfirmed ? "true" : "false", ClaimValueTypes.Boolean),
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            NotBefore = now.UtcDateTime,
            IssuedAt = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(_options.GetSigningKeyBytes()), SecurityAlgorithms.HmacSha256),
        };

        return new AccessToken(_handler.CreateToken(descriptor), expires);
    }
}
