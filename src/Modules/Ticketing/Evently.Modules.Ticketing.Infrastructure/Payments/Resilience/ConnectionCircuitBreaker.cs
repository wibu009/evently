using System.Collections.Concurrent;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;

namespace Evently.Modules.Ticketing.Infrastructure.Payments.Resilience;

/// <summary>
/// Isolates gateway failures per organizer connection: a broken or revoked connection opens its
/// own circuit without affecting any other organization or platform operation.
/// </summary>
internal sealed class ConnectionCircuitBreaker
{
    private const int FailureThreshold = 5;
    private static readonly TimeSpan OpenDuration = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(10);

    private readonly ConcurrentDictionary<Guid, CircuitState> _circuits = new();

    public async Task<T> ExecuteAsync<T>(
        Guid? connectionId,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken)
    {
        CircuitState? state = connectionId is { } id
            ? _circuits.GetOrAdd(id, _ => new CircuitState())
            : null;

        DateTime utcNow = DateTime.UtcNow;
        if (state is not null && state.IsOpen(utcNow))
        {
            throw new GatewayUnavailableException("This payment gateway connection is temporarily paused due to repeated errors.");
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(CallTimeout);

        try
        {
            T result = await action(timeoutCts.Token);
            state?.RecordSuccess();
            return result;
        }
        catch (GatewayAuthenticationException)
        {
            state?.Trip(utcNow);
            throw;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            state?.RecordFailure(utcNow);
            throw new GatewayUnavailableException("The payment gateway timed out.");
        }
        catch (HttpRequestException ex)
        {
            state?.RecordFailure(utcNow);
            throw new GatewayUnavailableException("The payment gateway is temporarily unreachable.", ex);
        }
    }

    public void Reset(Guid connectionId)
    {
        _circuits.TryRemove(connectionId, out _);
    }

    private sealed class CircuitState
    {
        private readonly Lock _gate = new();
        private int _consecutiveFailures;
        private DateTime? _openUntilUtc;

        public bool IsOpen(DateTime utcNow)
        {
            lock (_gate)
            {
                if (_openUntilUtc is null)
                {
                    return false;
                }

                if (utcNow >= _openUntilUtc.Value)
                {
                    _openUntilUtc = null;
                    _consecutiveFailures = 0;
                    return false;
                }

                return true;
            }
        }

        public void RecordSuccess()
        {
            lock (_gate)
            {
                _consecutiveFailures = 0;
                _openUntilUtc = null;
            }
        }

        public void RecordFailure(DateTime utcNow)
        {
            lock (_gate)
            {
                _consecutiveFailures++;
                if (_consecutiveFailures >= FailureThreshold)
                {
                    _openUntilUtc = utcNow.Add(OpenDuration);
                }
            }
        }

        public void Trip(DateTime utcNow)
        {
            lock (_gate)
            {
                _consecutiveFailures = FailureThreshold;
                _openUntilUtc = utcNow.Add(OpenDuration);
            }
        }
    }
}
