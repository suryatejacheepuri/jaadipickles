using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Admin;

public interface IAdminCatalogService
{
    Task<AdminDashboardDto> GetDashboardAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminCategoryListItemDto>> ListCategoriesAsync(CancellationToken cancellationToken);

    Task<Result<AdminCategoryDetailDto>> GetCategoryAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<AdminCategoryDetailDto>> CreateCategoryAsync(UpsertAdminCategoryRequest request, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<Result<AdminCategoryDetailDto>> UpdateCategoryAsync(Guid id, UpsertAdminCategoryRequest request, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<Result> DeactivateCategoryAsync(Guid id, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminProductListItemDto>> ListProductsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminProductInventoryExportRowDto>> ExportProductInventoryAsync(CancellationToken cancellationToken);

    Task<Result<AdminProductDetailDto>> GetProductAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<AdminProductDetailDto>> CreateProductAsync(UpsertAdminProductRequest request, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<Result<AdminProductDetailDto>> UpdateProductAsync(Guid id, UpsertAdminProductRequest request, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<Result> ArchiveProductAsync(Guid id, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<Result<UpdateVariantPriceResponse>> UpdateVariantPriceAsync(
        Guid variantId,
        UpdateVariantPriceRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PriceHistoryEntryDto>> GetVariantPriceHistoryAsync(Guid variantId, CancellationToken cancellationToken);

    Task<Result<AdminVariantDto>> AdjustVariantInventoryAsync(
        Guid variantId,
        AdjustVariantInventoryRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminBannerDto>> ListBannersAsync(CancellationToken cancellationToken);

    Task<Result<AdminBannerDto>> CreateBannerAsync(UpsertAdminBannerRequest request, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<Result<AdminBannerDto>> UpdateBannerAsync(Guid id, UpsertAdminBannerRequest request, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<Result> DeleteBannerAsync(Guid id, Guid actorUserId, ClientContext client, CancellationToken cancellationToken);

    Task<IReadOnlyList<AttributeDefinitionDto>> ListAttributeDefinitionsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminTaxClassDto>> ListTaxClassesAsync(CancellationToken cancellationToken);
}