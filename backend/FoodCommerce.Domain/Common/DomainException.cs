namespace FoodCommerce.Domain.Common;

/// <summary>
/// Raised when a domain invariant would be violated. Indicates a programming error or an
/// unvalidated request reaching the domain; user-facing validation happens in the application layer.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException()
    {
    }

    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
