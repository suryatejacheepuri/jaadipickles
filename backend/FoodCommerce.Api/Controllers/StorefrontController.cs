using Asp.Versioning;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/storefront")]
[AllowAnonymous]
public sealed class StorefrontController(ICatalogQueries catalog) : ControllerBase
{
    [HttpGet("navigation")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any, VaryByHeader = "Accept-Encoding")]
    [ProducesResponseType<IReadOnlyList<NavigationCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Navigation(CancellationToken cancellationToken)
    {
        var items = await catalog.GetNavigationAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("homepage")]
    [ResponseCache(Duration = 120, Location = ResponseCacheLocation.Any, VaryByHeader = "Accept-Encoding")]
    [ProducesResponseType<HomepageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Homepage(CancellationToken cancellationToken) =>
        Ok(await catalog.GetHomepageAsync(cancellationToken));

    [HttpGet("sitemap")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any, VaryByHeader = "Accept-Encoding")]
    [ProducesResponseType<IReadOnlyList<SitemapEntryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Sitemap(CancellationToken cancellationToken) =>
        Ok(await catalog.GetSitemapEntriesAsync(cancellationToken));

    [HttpGet("categories/{slug}")]
    [ResponseCache(Duration = 120, Location = ResponseCacheLocation.Any, VaryByHeader = "Accept-Encoding")]
    [ProducesResponseType<CategoryPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Category(string slug, CancellationToken cancellationToken)
    {
        var result = await catalog.GetCategoryBySlugAsync(slug, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpGet("products/{slug}")]
    [ResponseCache(Duration = 120, Location = ResponseCacheLocation.Any, VaryByHeader = "Accept-Encoding")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Product(string slug, CancellationToken cancellationToken)
    {
        var result = await catalog.GetProductBySlugAsync(slug, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpGet("products")]
    [ProducesResponseType<ProductListPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Products(
        [FromQuery] string? q,
        [FromQuery] string? categorySlug,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? sort,
        [FromQuery] string? cursor,
        [FromQuery] int pageSize = 24,
        [FromQuery] bool inStockOnly = false,
        CancellationToken cancellationToken = default)
    {
        var request = new ProductListRequest(
            q,
            categorySlug,
            minPrice,
            maxPrice,
            ParseSort(sort),
            cursor,
            pageSize,
            inStockOnly);

        var result = await catalog.ListProductsAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("newsletter/subscribe")]
    [ProducesResponseType<SubscribeNewsletterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubscribeNewsletter(
        [FromBody] SubscribeNewsletterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await catalog.SubscribeNewsletterAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("contact")]
    [ProducesResponseType<SubmitContactResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitContact(
        [FromBody] SubmitContactRequest request,
        CancellationToken cancellationToken)
    {
        var result = await catalog.SubmitContactAsync(request, HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    private static ProductListSort ParseSort(string? sort) =>
        sort?.Trim().ToLowerInvariant() switch
        {
            "price_asc" => ProductListSort.PriceAsc,
            "price_desc" => ProductListSort.PriceDesc,
            "name" => ProductListSort.Name,
            "newest" or null or "" => ProductListSort.Newest,
            _ => ProductListSort.Newest,
        };
}