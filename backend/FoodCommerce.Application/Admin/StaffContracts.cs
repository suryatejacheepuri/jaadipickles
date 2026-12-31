namespace FoodCommerce.Application.Admin;

public sealed record AdminStaffListItemDto(
    Guid Id,
    string FullName,
    string MobileNumber,
    string Status,
    DateTimeOffset? LastLoginAtUtc,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateStaffRequest(string FullName, string MobileNumber, string Password, string ConfirmPassword);

public sealed record ResetStaffPasswordRequest(string Password, string ConfirmPassword);

public static class AdminStaffErrorCodes
{
    public const string NotFound = "admin.staff_not_found";
    public const string MobileTaken = "admin.staff_mobile_taken";
}