using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Evently.Common.Security;

/// <summary>
/// Escalating temporary blocks. A client that keeps being rejected (a flood, a scanner, a brute-force script) is cut off
/// before it costs anything: first for a minute, then double each time it comes back, up to an hour. State is bounded, so
/// an attacker rotating addresses cannot use the tracker itself to exhaust memory. State is per host, which is why the
/// edge (gateway) is the first line.
/// </summary>
public sealed class PenaltyBox(IOptions<AbuseProtectionOptions> options, TimeProvider timeProvider, ILogger<PenaltyBox> logger)
{
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private long _lastSweepTicks;

    public int TrackedClients => _entries.Count;

    /// <summary>True while the client is blocked; <paramref name="retryAfter"/> is the time left.</summary>
    public bool TryGetBlock(string key, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;
        if (!options.Value.Penalty.Enabled || !_entries.TryGetValue(key, out Entry? entry))
        {
            return false;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        lock (entry)
        {
            if (entry.BlockedUntil <= now)
            {
                return false;
            }

            retryAfter = entry.BlockedUntil - now;
            return true;
        }
    }

    /// <summary>Counts one rejection; enough of them inside the window start a block.</summary>
    public void RecordRejection(string key)
    {
        PenaltyOptions penalty = options.Value.Penalty;
        if (!penalty.Enabled)
        {
            return;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        if (!_entries.TryGetValue(key, out Entry? entry))
        {
            if (_entries.Count >= penalty.MaxTrackedClients)
            {
                Sweep(now, penalty);
                if (_entries.Count >= penalty.MaxTrackedClients)
                {
                    return;
                }
            }

            entry = _entries.GetOrAdd(key, _ => new Entry(now));
        }

        TimeSpan block;
        int strikes;
        lock (entry)
        {
            if (entry.BlockedUntil > now)
            {
                return;
            }

            entry.LastSeen = now;
            if (now - entry.WindowStart > TimeSpan.FromSeconds(penalty.RejectionWindowSeconds))
            {
                entry.WindowStart = now;
                entry.Rejections = 0;
            }

            entry.Rejections++;
            if (entry.Rejections < penalty.RejectionsToBlock)
            {
                return;
            }

            if (now - entry.BlockedUntil > TimeSpan.FromSeconds(penalty.StrikeMemorySeconds))
            {
                entry.Strikes = 0;
            }

            entry.Strikes++;
            strikes = entry.Strikes;
            block = TimeSpan.FromSeconds(Math.Min(penalty.MaxBlockSeconds, penalty.BlockSeconds * Math.Pow(2, Math.Min(entry.Strikes - 1, 20))));
            entry.BlockedUntil = now + block;
            entry.Rejections = 0;
        }

        logger.LogWarning(
            "Client {Client} blocked for {Seconds}s after repeated rate-limit rejections (block {Strike})",
            ClientKey.Label(key),
            (int)block.TotalSeconds,
            strikes);
    }

    private void Sweep(DateTimeOffset now, PenaltyOptions penalty)
    {
        // At most one sweep every 10 seconds, so a flood of new keys cannot turn the sweep into the cost.
        long ticks = now.UtcTicks;
        long last = Interlocked.Read(ref _lastSweepTicks);
        if (ticks - last < TimeSpan.TicksPerSecond * 10 || Interlocked.CompareExchange(ref _lastSweepTicks, ticks, last) != last)
        {
            return;
        }

        var memory = TimeSpan.FromSeconds(Math.Max(penalty.StrikeMemorySeconds, penalty.RejectionWindowSeconds));
        foreach (KeyValuePair<string, Entry> pair in _entries)
        {
            Entry entry = pair.Value;
            bool stale;
            lock (entry)
            {
                stale = entry.BlockedUntil <= now && now - entry.LastSeen > memory;
            }

            if (stale)
            {
                _entries.TryRemove(pair.Key, out _);
            }
        }
    }

    private sealed class Entry(DateTimeOffset now)
    {
        public DateTimeOffset WindowStart { get; set; } = now;

        public DateTimeOffset LastSeen { get; set; } = now;

        public DateTimeOffset BlockedUntil { get; set; } = DateTimeOffset.MinValue;

        public int Rejections { get; set; }

        public int Strikes { get; set; }
    }
}
