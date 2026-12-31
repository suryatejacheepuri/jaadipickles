using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Admin;

public interface IAdminStaffService
{
    Task<IReadOnlyList<AdminStaffListItemDto>> ListAsync(CancellationToken cancellationToken);

    Task<Result<AdminStaffListItemDto>> CreateAsync(CreateStaffRequest request, CancellationToken cancellationToken);

    Task<Result<AdminStaffListItemDto>> SuspendAsync(Guid staffId, CancellationToken cancellationToken);

    Task<Result<AdminStaffListItemDto>> ReactivateAsync(Guid staffId, CancellationToken cancellationToken);

    Task<Result> ResetPasswordAsync(Guid staffId, ResetStaffPasswordRequest request, CancellationToken cancellationToken);
}