using FoodCommerce.Application.Security;
using Xunit;

namespace FoodCommerce.UnitTests.Application;

public sealed class SafeHttpUrlRulesTests
{
    [Theory]
    [InlineData("https://cdn.example.com/a.jpg")]
    [InlineData("http://localhost:4200/media/x.png")]
    public void Allows_http_https(string url) => Assert.True(SafeHttpUrlRules.IsAllowedHttpUrl(url, required: true));

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,evil")]
    [InlineData("file:///etc/passwd")]
    public void Blocks_active_content_schemes(string url) => Assert.False(SafeHttpUrlRules.IsAllowedHttpUrl(url, required: true));

    [Fact]
    public void Optional_url_can_be_empty() => Assert.True(SafeHttpUrlRules.IsAllowedHttpUrl(null, required: false));
}