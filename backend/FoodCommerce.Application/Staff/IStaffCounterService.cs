using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Staff;

public interface IStaffCounterService
{
    Task<IReadOnlyList<StaffCatalogProductDto>> GetCatalogAsync(string? search, CancellationToken cancellationToken);

    Task<Result<StaffSaleResultDto>> RecordSaleAsync(Guid staffUserId, RecordStaffSaleRequest request, CancellationToken cancellationToken);

    Task<Result<StaffCustomerLookupDto>> LookupCustomerByMobileAsync(string mobile, CancellationToken cancellationToken);
}