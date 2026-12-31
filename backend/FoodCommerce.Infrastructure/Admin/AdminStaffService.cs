using FluentValidation;
using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Auth;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.Infrastructure.Admin;

internal sealed class AdminStaffService(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider,
    IValidator<CreateStaffRequest> createValidator,
    IValidator<ResetStaffPasswordRequest> resetValidator) : IAdminStaffService
{
    public async Task<IReadOnlyList<AdminStaffListItemDto>> ListAsync(CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .Where(u => u.Roles.Any(r => r.RoleId == Roles.StaffId))
            .OrderBy(u => u.FullName)
            .Select(u => new AdminStaffListItemDto(
                u.Id,
                u.FullName,
                u.MobileNumber,
                u.Status.ToString(),
                u.LastLoginAtUtc,
                u.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<Result<AdminStaffListItemDto>> CreateAsync(CreateStaffRequest request, CancellationToken cancellationToken)
    {
        var validation = await createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Error.Validation(validation.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
        }

        var mobile = MobileNumbers.NormalizeIndian(request.MobileNumber)!;
        if (await db.Users.AnyAsync(u => u.MobileNumber == mobile, cancellationToken))
        {
            return Error.Conflict(AdminStaffErrorCodes.MobileTaken, "A user with this mobile number already exists.", "mobileNumber");
        }

        var now = timeProvider.GetUtcNow();
        var user = User.RegisterStaff(request.FullName, mobile, passwordHasher.Hash(request.Password), now);
        var staffRole = await db.Roles.SingleAsync(r => r.Id == Roles.StaffId, cancellationToken);
        user.AssignRole(staffRole, now);
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return Map(user);
    }

    public async Task<Result<AdminStaffListItemDto>> SuspendAsync(Guid staffId, CancellationToken cancellationToken)
    {
        var user = await FindStaffAsync(staffId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        user.Suspend();
        user.UpdatedAtUtc = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Map(user);
    }

    public async Task<Result<AdminStaffListItemDto>> ReactivateAsync(Guid staffId, CancellationToken cancellationToken)
    {
        var user = await FindStaffAsync(staffId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        user.Reactivate();
        user.UpdatedAtUtc = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Map(user);
    }

    public async Task<Result> ResetPasswordAsync(Guid staffId, ResetStaffPasswordRequest request, CancellationToken cancellationToken)
    {
        var validation = await resetValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Error.Validation(validation.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
        }

        var user = await FindStaffAsync(staffId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        user.ChangePasswordHash(passwordHasher.Hash(request.Password), timeProvider.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<User?> FindStaffAsync(Guid staffId, CancellationToken cancellationToken) =>
        await db.Users
            .Include(u => u.Roles)
            .SingleOrDefaultAsync(u => u.Id == staffId && u.Roles.Any(r => r.RoleId == Roles.StaffId), cancellationToken);

    private static AdminStaffListItemDto Map(User u) =>
        new(u.Id, u.FullName, u.MobileNumber, u.Status.ToString(), u.LastLoginAtUtc, u.CreatedAtUtc);

    private static Error NotFound() =>
        new(AdminStaffErrorCodes.NotFound, "Staff member not found.", ErrorType.NotFound);
}