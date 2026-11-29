using GetWorkDone.Domain.SharedKernel;

namespace GetWorkDone.Infrastructure.Persistence.Outbox;

/// <summary>
/// A domain event persisted in the same transaction as the state change that
/// produced it. A background dispatcher publishes pending rows and marks them
/// processed. This is the only sanctioned mechanism for cross-module side
/// effects — never fire-and-forget for financial operations.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; private set; }

    /// <summary>Assembly-qualified event type name, used to rehydrate the payload.</summary>
    public string Type { get; private set; } = string.Empty;

    /// <summary>Serialised event payload (JSON).</summary>
    public string Payload { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    /// <summary>Number of failed dispatch attempts. Used for backoff and alerting.</summary>
    public int Attempts { get; private set; }

    /// <summary>Last error message, truncated. Never contains secrets.</summary>
    public string? LastError { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage FromDomainEvent(IDomainEvent domainEvent, string type, string payload) =>
        new()
        {
            Id = domainEvent.EventId,
            Type = type,
            Payload = payload,
            OccurredAt = domainEvent.OccurredAt,
        };

    public void MarkProcessed(DateTimeOffset processedAt)
    {
        ProcessedAt = processedAt;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error.Length > 1000 ? error[..1000] : error;
    }
}
