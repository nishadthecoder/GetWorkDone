namespace GetWorkDone.Domain.SharedKernel;

/// <summary>
/// Marker interface for a domain event. Domain events describe something that
/// already happened inside a module and are dispatched after the owning
/// aggregate is persisted, inside the same transaction (transactional outbox).
/// </summary>
public interface IDomainEvent
{
    /// <summary>Unique identifier of this event instance, used for de-duplication.</summary>
    Guid EventId { get; }

    /// <summary>UTC timestamp at which the event occurred.</summary>
    DateTimeOffset OccurredAt { get; }
}

/// <summary>
/// Base record for domain events. Immutable by construction.
/// </summary>
public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();

    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
}
