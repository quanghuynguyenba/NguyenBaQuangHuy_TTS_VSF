namespace Users.Contracts;

/// <summary>
/// Scoped accessor for the authenticated guest ID of the current request.
/// Returns <see langword="null"/> when no valid guest session is attached (e.g. anonymous endpoints).
/// </summary>
public interface IGuestContext
{
    Guid? GuestId { get; }
}
