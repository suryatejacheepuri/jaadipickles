using FoodCommerce.Domain.Identity;
using FoodCommerce.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FoodCommerce.Api.Auth;

public static class AuthorizationPolicies
{
    public const string Admin = "Admin";
    public const string CatalogManagement = "CatalogManagement";
    public const string CatalogRead = "CatalogRead";
    public const string OrderManagement = "OrderManagement";
    public const string OrderRead = "OrderRead";
    public const string StaffCounter = "StaffCounter";
}

public static class AuthenticationSetup
{
    public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RefreshCookieOptions>(configuration.GetSection(RefreshCookieOptions.SectionName));
        services.AddSingleton<RefreshTokenCookie>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(jwt.GetSigningKeyBytes()),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "name",
                    RoleClaimType = "role",
                };
            });

        services.AddAuthorizationBuilder()
            // Secure by default: every endpoint requires an authenticated user unless marked [AllowAnonymous].
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(AuthorizationPolicies.Admin, p => p.RequireRole(Roles.Admin))
            .AddPolicy(AuthorizationPolicies.CatalogManagement, p => p.RequireRole(Roles.Admin, Roles.CatalogManager))
            .AddPolicy(AuthorizationPolicies.CatalogRead, p => p.RequireRole(Roles.Admin, Roles.CatalogManager, Roles.Staff))
            .AddPolicy(AuthorizationPolicies.OrderManagement, p => p.RequireRole(Roles.Admin, Roles.OrderManager))
            .AddPolicy(AuthorizationPolicies.OrderRead, p => p.RequireRole(Roles.Admin, Roles.OrderManager, Roles.Staff))
            .AddPolicy(AuthorizationPolicies.StaffCounter, p => p.RequireRole(Roles.Admin, Roles.Staff));

        return services;
    }
}
