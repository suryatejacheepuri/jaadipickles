using FoodCommerce.Application.Catalog;

namespace FoodCommerce.UnitTests.Application;

public sealed class CatalogQueryTests
{
    private static readonly Guid SampleId = Guid.Parse("a1111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset SamplePublished = new(2025, 6, 15, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Cursor_round_trips_id_and_published_at()
    {
        var encoded = ProductListCursor.Encode(SampleId, SamplePublished);

        Assert.True(ProductListCursor.TryDecode(encoded, out var id, out var publishedAt, out var sortKey));
        Assert.Equal(SampleId, id);
        Assert.Equal(SamplePublished, publishedAt);
        Assert.Null(sortKey);
    }

    [Fact]
    public void Cursor_round_trips_optional_sort_key()
    {
        var encoded = ProductListCursor.Encode(SampleId, SamplePublished, "249.00");

        Assert.True(ProductListCursor.TryDecode(encoded, out _, out _, out var sortKey));
        Assert.Equal("249.00", sortKey);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-base64!!!")]
    [InlineData(null)]
    public void Invalid_cursors_fail_decode(string? cursor)
    {
        Assert.False(ProductListCursor.TryDecode(cursor, out _, out _, out _));
    }

    [Fact]
    public void Newsletter_validator_rejects_blank_email()
    {
        var validator = new SubscribeNewsletterRequestValidator();
        var result = validator.Validate(new SubscribeNewsletterRequest("   "));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SubscribeNewsletterRequest.Email));
    }

    [Fact]
    public void Newsletter_validator_accepts_valid_email()
    {
        var validator = new SubscribeNewsletterRequestValidator();
        Assert.True(validator.Validate(new SubscribeNewsletterRequest("shopper@example.com")).IsValid);
    }
}