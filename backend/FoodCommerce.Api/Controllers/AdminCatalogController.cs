using System.Globalization;
using System.Security.Claims;
using Asp.Versioning;
using FoodCommerce.Api.Admin;
using FoodCommerce.Api.Auth;
using FoodCommerce.Api.Infrastructure;
using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodCommerce.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/catalog")]
[Authorize(Policy = AuthorizationPolicies.CatalogRead)]
public sealed class AdminCatalogController(IAdminCatalogService catalog) : ControllerBase
{
    [HttpGet("dashboard")]
    [ProducesResponseType<AdminDashboardDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Dashboard(
        [FromQuery] string? from,
        [FromQuery] string? to,
        CancellationToken cancellationToken)
    {
        var range = AdminDashboardDateRange.Resolve(from, to, DateOnly.FromDateTime(DateTime.UtcNow));
        if (range.Error is { } err)
        {
            return Problem(title: err, statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(await catalog.GetDashboardAsync(range.From, range.To, cancellationToken));
    }

    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<AdminCategoryListItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListCategories(CancellationToken cancellationToken) =>
        Ok(await catalog.ListCategoriesAsync(cancellationToken));

    [HttpGet("categories/{id:guid}")]
    [ProducesResponseType<AdminCategoryDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCategory(Guid id, CancellationToken cancellationToken)
    {
        var result = await catalog.GetCategoryAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("categories")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    [ProducesResponseType<AdminCategoryDetailDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateCategory([FromBody] UpsertAdminCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.CreateCategoryAsync(request, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetCategory), new { id = result.Value.Id, version = "1.0" }, result.Value)
            : this.ToProblem(result.Error!);
    }

    [HttpPut("categories/{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpsertAdminCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.UpdateCategoryAsync(id, request, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("categories/{id:guid}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> DeactivateCategory(Guid id, CancellationToken cancellationToken)
    {
        var result = await catalog.DeactivateCategoryAsync(id, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    [HttpGet("products")]
    public async Task<IActionResult> ListProducts(CancellationToken cancellationToken) =>
        Ok(await catalog.ListProductsAsync(cancellationToken));

    [HttpGet("products/inventory-export")]
    public async Task<IActionResult> ExportProductInventory(CancellationToken cancellationToken)
    {
        var rows = await catalog.ExportProductInventoryAsync(cancellationToken);
        var bytes = CsvExport.ToUtf8BomFile(
            [
                "Product",
                "Category",
                "Pack",
                "Grams",
                "SKU",
                "Selling price",
                "Discount price",
                "Effective price",
                "Track stock",
                "On hand",
                "Reserved",
            ],
            rows.Select(r => new List<string?>
            {
                r.ProductName,
                r.CategoryName,
                r.VariantName,
                r.NetWeightGrams?.ToString(CultureInfo.InvariantCulture) ?? "",
                r.Sku,
                CsvExport.FormatDecimal(r.SellingPrice),
                r.DiscountPrice is null ? "" : CsvExport.FormatDecimal(r.DiscountPrice.Value),
                CsvExport.FormatDecimal(r.EffectivePrice),
                r.TrackInventory ? "Yes" : "No",
                r.QuantityOnHand.ToString(CultureInfo.InvariantCulture),
                r.QuantityReserved.ToString(CultureInfo.InvariantCulture),
            }));
        var name = $"jaadi-products-inventory-{DateTime.UtcNow:yyyyMMdd}.csv";
        return File(bytes, "text/csv", name);
    }

    [HttpGet("products/{id:guid}")]
    public async Task<IActionResult> GetProduct(Guid id, CancellationToken cancellationToken)
    {
        var result = await catalog.GetProductAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("products")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> CreateProduct([FromBody] UpsertAdminProductRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.CreateProductAsync(request, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetProduct), new { id = result.Value.Id, version = "1.0" }, result.Value)
            : this.ToProblem(result.Error!);
    }

    [HttpPut("products/{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] UpsertAdminProductRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.UpdateProductAsync(id, request, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPost("products/{id:guid}/archive")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> ArchiveProduct(Guid id, CancellationToken cancellationToken)
    {
        var result = await catalog.ArchiveProductAsync(id, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    [HttpPut("variants/{variantId:guid}/price")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    [ProducesResponseType<UpdateVariantPriceResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePrice(Guid variantId, [FromBody] UpdateVariantPriceRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.UpdateVariantPriceAsync(variantId, request, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpGet("variants/{variantId:guid}/price-history")]
    public async Task<IActionResult> PriceHistory(Guid variantId, CancellationToken cancellationToken) =>
        Ok(await catalog.GetVariantPriceHistoryAsync(variantId, cancellationToken));

    [HttpPut("variants/{variantId:guid}/inventory")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> AdjustInventory(Guid variantId, [FromBody] AdjustVariantInventoryRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.AdjustVariantInventoryAsync(variantId, request, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpGet("banners")]
    public async Task<IActionResult> ListBanners(CancellationToken cancellationToken) =>
        Ok(await catalog.ListBannersAsync(cancellationToken));

    [HttpPost("banners")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> CreateBanner([FromBody] UpsertAdminBannerRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.CreateBannerAsync(request, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpPut("banners/{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> UpdateBanner(Guid id, [FromBody] UpsertAdminBannerRequest request, CancellationToken cancellationToken)
    {
        var result = await catalog.UpdateBannerAsync(id, request, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    [HttpDelete("banners/{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CatalogManagement)]
    public async Task<IActionResult> DeleteBanner(Guid id, CancellationToken cancellationToken)
    {
        var result = await catalog.DeleteBannerAsync(id, ActorId(), HttpContext.ToClientContext(), cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    [HttpGet("attribute-definitions")]
    public async Task<IActionResult> AttributeDefinitions(CancellationToken cancellationToken) =>
        Ok(await catalog.ListAttributeDefinitionsAsync(cancellationToken));

    [HttpGet("tax-classes")]
    public async Task<IActionResult> TaxClasses(CancellationToken cancellationToken) =>
        Ok(await catalog.ListTaxClassesAsync(cancellationToken));

    private Guid ActorId()
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
        {
            throw new InvalidOperationException("Authenticated admin user id is required.");
        }

        return userId;
    }
}