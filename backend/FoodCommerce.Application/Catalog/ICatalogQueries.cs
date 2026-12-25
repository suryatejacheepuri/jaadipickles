using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Catalog;

public interface ICatalogQueries
{
    Task<IReadOnlyList<NavigationCategoryDto>> GetNavigationAsync(CancellationToken cancellationToken);

    Task<HomepageDto> GetHomepageAsync(CancellationToken cancellationToken);

    Task<Result<CategoryPageDto>> GetCategoryBySlugAsync(string slug, CancellationToken cancellationToken);

    Task<Result<ProductListPageDto>> ListProductsAsync(ProductListRequest request, CancellationToken cancellationToken);

    Task<Result<ProductDetailDto>> GetProductBySlugAsync(string slug, CancellationToken cancellationToken);

    Task<Result<SubscribeNewsletterResponse>> SubscribeNewsletterAsync(
        SubscribeNewsletterRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SitemapEntryDto>> GetSitemapEntriesAsync(CancellationToken cancellationToken);

    Task<Result<SubmitContactResponse>> SubmitContactAsync(
        SubmitContactRequest request,
        ClientContext client,
        CancellationToken cancellationToken);
}