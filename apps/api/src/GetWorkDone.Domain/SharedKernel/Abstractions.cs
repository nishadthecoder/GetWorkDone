namespace GetWorkDone.Domain.SharedKernel;

/// <summary>
/// Abstraction over the system clock so time-dependent behaviour is testable.
/// All persisted timestamps are UTC.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

/// <summary>
/// The authenticated principal for the current request. Populated by the API
/// host from the validated access token — never from client-supplied headers
/// or body fields.
/// </summary>
public interface ICurrentUser
{
    /// <summary>True when the request carries a valid authenticated identity.</summary>
    bool IsAuthenticated { get; }

    /// <summary>Account identifier, or <c>null</c> for anonymous requests.</summary>
    Guid? UserId { get; }

    /// <summary>Roles granted to the current principal. Empty when anonymous.</summary>
    IReadOnlyCollection<string> Roles { get; }

    /// <summary>True when the principal holds the given role.</summary>
    bool IsInRole(string role);
}
