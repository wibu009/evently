namespace Evently.Common.Infrastructure.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; init; }
    public string Type { get; init; }
    public string Content { get; init; }
    public DateTime OccurredOnUtc { get; init; }
    public DateTime? ProcessedOnUtc { get; init; }
    public string? Error { get; init; }

    /// <summary>Processing attempts so far (see MessageRetryPolicy).</summary>
    public int Attempts { get; init; }

    /// <summary>When a failed message becomes due again; null when not waiting.</summary>
    public DateTime? NextAttemptOnUtc { get; init; }
}
