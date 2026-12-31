using FoodCommerce.Domain.Common;

namespace FoodCommerce.Domain.Identity;

public sealed class Role : Entity
{
    private Role()
    {
    }

    public Role(Guid id, string name, string description)
    {
        Id = id;
        Name = name;
        NormalizedName = name.ToUpperInvariant();
        Description = description;
    }

    public string Name { get; private set; } = string.Empty;

    public string NormalizedName { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;
}

/// <summary>Well-known roles. Ids are fixed so they can be seeded by migrations.</summary>
public static class Roles
{
    public const string Customer = "Customer";
    public const string Admin = "Admin";
    public const string CatalogManager = "CatalogManager";
    public const string OrderManager = "OrderManager";
    public const string Staff = "Staff";

    public static readonly Guid CustomerId = new("6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a01");
    public static readonly Guid AdminId = new("6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a02");
    public static readonly Guid CatalogManagerId = new("6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a03");
    public static readonly Guid OrderManagerId = new("6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a04");
    public static readonly Guid StaffId = new("6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a05");
}

public sealed class UserRole
{
    private UserRole()
    {
    }

    internal UserRole(Guid userId, Role role, DateTimeOffset assignedAtUtc)
    {
        UserId = userId;
        RoleId = role.Id;
        Role = role;
        AssignedAtUtc = assignedAtUtc;
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }

    public Role Role { get; private set; } = null!;

    public DateTimeOffset AssignedAtUtc { get; private set; }
}
