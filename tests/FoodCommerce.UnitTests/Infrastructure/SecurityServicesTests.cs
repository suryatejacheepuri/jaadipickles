using System.Security.Cryptography;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FoodCommerce.UnitTests.Infrastructure;

public sealed class SecurityServicesTests
{
    private static Pbkdf2PasswordHasher Hasher(int iterations = 10_000) =>
        new(Options.Create(new PasswordHashingOptions { Iterations = iterations }));

    [Fact]
    public void Password_hash_is_salted_and_verifiable()
    {
        var hasher = Hasher();
        const string password = "Mango&Chilli2026";

        var first = hasher.Hash(password);
        var second = hasher.Hash(password);

        Assert.DoesNotContain(password, first, StringComparison.Ordinal);
        Assert.NotEqual(first, second);
        Assert.Equal(PasswordCheck.Success, hasher.Verify(first, password));
        Assert.Equal(PasswordCheck.Failed, hasher.Verify(first, "mango&chilli2026"));
    }

    [Fact]
    public void Increasing_iterations_flags_existing_hashes_for_rehash()
    {
        var old = Hasher(10_000).Hash("Mango&Chilli2026");
        Assert.Equal(PasswordCheck.SuccessRehashNeeded, Hasher(20_000).Verify(old, "Mango&Chilli2026"));
    }

    [Fact]
    public void Malformed_hash_fails_verification() =>
        Assert.Equal(PasswordCheck.Failed, Hasher().Verify(Convert.ToBase64String(new byte[] { 1, 0, 0 }), "x"));

    [Fact]
    public void Secure_tokens_are_unique_high_entropy_and_hashed_deterministically()
    {
        var service = new SecureTokenService();
        var tokens = Enumerable.Range(0, 200).Select(_ => service.GenerateToken()).ToHashSet();

        Assert.Equal(200, tokens.Count);
        Assert.All(tokens, t => Assert.Equal(64, t.Length));
        var sample = tokens.First();
        Assert.Equal(service.Hash(sample), service.Hash(sample));
        Assert.Equal(64, service.Hash(sample).Length);
        Assert.NotEqual(sample, service.Hash(sample));
    }

    [Fact]
    public async Task Access_token_contains_expected_claims_and_validates()
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var options = new JwtOptions { Issuer = "iss", Audience = "aud", SigningKey = key, AccessTokenLifetime = TimeSpan.FromMinutes(15) };
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var issuer = new JwtAccessTokenIssuer(Options.Create(options), time);
        var user = User.Register("Asha Rao", "asha@example.com", "+919876543210", "hash", time.GetUtcNow());

        var token = issuer.Issue(user, [Roles.Customer, Roles.Admin]);

        Assert.Equal(time.GetUtcNow().AddMinutes(15), token.ExpiresAtUtc);
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = "iss",
            ValidAudience = "aud",
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(key)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        });

        Assert.True(result.IsValid, result.Exception?.Message);
        var jwt = (JsonWebToken)result.SecurityToken;
        Assert.Equal("asha@example.com", jwt.GetClaim("email").Value);
        Assert.Equal(["Customer", "Admin"], jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value));
        Assert.DoesNotContain(jwt.Claims, c => c.Value.Contains("hash", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Access_token_signed_with_another_key_is_rejected()
    {
        var options = new JwtOptions { Issuer = "iss", Audience = "aud", SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) };
        var token = new JwtAccessTokenIssuer(Options.Create(options), TimeProvider.System)
            .Issue(User.Register("A B", "a@b.co", "+919876543210", "h", DateTimeOffset.UtcNow), []);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = "iss",
            ValidAudience = "aud",
            IssuerSigningKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)),
        });

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-base64!!")]
    [InlineData("c2hvcnQ=")]
    public void Weak_or_malformed_signing_keys_are_refused(string key) =>
        Assert.Throws<InvalidOperationException>(() => new JwtOptions { SigningKey = key }.GetSigningKeyBytes());
}
