using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FoodCommerce.IntegrationTests.Infrastructure;

namespace FoodCommerce.IntegrationTests.Security;

[Collection(DatabaseCollection.Name)]
public sealed class SecurityHardeningTests(SqlServerFixture database)
{
    private readonly ApiFactory _api = database.GetApi("security", new Dictionary<string, string?>
    {
        ["Database:SeedCatalogOnStartup"] = "true",
        ["BootstrapAdmin:Email"] = "sec.admin@example.com",
        ["BootstrapAdmin:Password"] = "Admin&Pickle2026",
        ["BootstrapAdmin:MobileNumber"] = "+919555555555",
        ["Razorpay:Mode"] = "Simulated",
        ["Razorpay:KeySecret"] = "jaadi_simulated_secret",
        ["Razorpay:WebhookSecret"] = "jaadi_simulated_webhook_secret",
        ["RateLimiting:UseSqlServerStore"] = "true",
        ["RateLimiting:Login:PermitLimit"] = "100000",
        ["RateLimiting:LoginPerEmail:PermitLimit"] = "3",
        ["RateLimiting:LoginPerEmail:Window"] = "00:05:00",
    });

    [Fact]
    public async Task Razorpay_webhook_rejects_missing_signature()
    {
        var client = _api.CreateApiClient();
        using var hook = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/razorpay")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(hook)).StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_list_admin_orders()
    {
        var client = _api.CreateApiClient();
        var user = await client.RegisterAsync(TestUser.Random("Customer&Pickle2026"));
        using var request = await client.GetWithTokenAsync("/api/v1/admin/orders", user.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, request.StatusCode);
    }

    [Fact]
    public async Task Login_is_rate_limited_per_email_across_requests()
    {
        var client = _api.CreateApiClient();
        var email = $"locked.{Guid.NewGuid():N}@example.com";
        await client.RegisterAsync(TestUser.Random("Customer&Pickle2026") with { Email = email });

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(email, "Wrong&Password1")).Response.StatusCode);
        }

        var limited = await client.LoginAsync(email, "Wrong&Password1");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.Response.StatusCode);
    }

    [Fact]
    public async Task Admin_banner_rejects_javascript_image_url()
    {
        var client = _api.CreateApiClient();
        var admin = await client.LoginAsync("sec.admin@example.com", "Admin&Pickle2026");
        Assert.True(admin.Response.IsSuccessStatusCode);
        Assert.NotNull(admin.AccessToken);
        using var create = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/catalog/banners")
        {
            Content = JsonContent.Create(new
            {
                placement = "HomeHero",
                title = "Bad banner",
                subtitle = (string?)null,
                callToActionText = "Shop",
                linkUrl = (string?)null,
                desktopImageUrl = "javascript:alert(1)",
                mobileImageUrl = (string?)null,
                altText = "test",
                categoryId = (Guid?)null,
                displayOrder = 0,
                startsAtUtc = (DateTimeOffset?)null,
                endsAtUtc = (DateTimeOffset?)null,
                isActive = true,
            }),
        };
        create.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", admin.AccessToken);
        create.Headers.Add("X-Requested-With", "JaadiPickles");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(create)).StatusCode);
    }
}