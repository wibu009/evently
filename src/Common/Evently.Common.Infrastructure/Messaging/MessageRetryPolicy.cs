namespace Evently.Common.Infrastructure.Messaging;

/// <summary>
/// Retry rules shared by every module's outbox and inbox processors.
/// A failed message is NOT marked processed: it is retried with exponential backoff
/// (5 s, 10 s, 20 s … capped at 15 min) and only dead-lettered after
/// <see cref="MaxAttempts"/> failures, at which point it is logged as critical.
/// Handlers are idempotent per consumer, so a retry never re-runs a handler that already succeeded.
/// </summary>
public static class MessageRetryPolicy
{
    public const int MaxAttempts = 20;

    /// <summary>SQL predicate selecting messages that are due for (another) attempt.</summary>
    public const string DueFilter = "processed_on_utc IS NULL AND (next_attempt_on_utc IS NULL OR next_attempt_on_utc <= now())";

    /// <summary>
    /// SQL that records one attempt for message <c>@Id</c> in <paramref name="table"/>
    /// and returns the attempt count. Parameters: <c>@Id</c>, <c>@Now</c>, <c>@Error</c>, <c>@MaxAttempts</c>.
    /// </summary>
    public static string RecordAttemptSql(string table) =>
        $"""
         UPDATE {table}
         SET attempts = attempts + 1,
             error = @Error,
             processed_on_utc = CASE
                 WHEN @Error::text IS NULL OR attempts + 1 >= @MaxAttempts THEN @Now
                 ELSE NULL
             END,
             next_attempt_on_utc = CASE
                 WHEN @Error::text IS NULL THEN NULL
                 ELSE @Now + make_interval(secs => LEAST(900, 5 * power(2, attempts)))
             END
         WHERE id = @Id
         RETURNING attempts
         """;
}
