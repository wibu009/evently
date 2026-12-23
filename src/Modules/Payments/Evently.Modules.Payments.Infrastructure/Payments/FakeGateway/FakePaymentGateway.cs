using System.Collections.Concurrent;
using Evently.Modules.Payments.Application.Abstractions.Payments;

namespace Evently.Modules.Payments.Infrastructure.Payments.FakeGateway;

internal sealed class FakePaymentGateway : IPaymentGateway, IPaymentSimulator
{
    public const string ProviderName = "fake";

    private const string SecretSeparator = "_secret_";

    private readonly ConcurrentDictionary<string, FakeIntent> _intents = new(StringComparer.Ordinal);

    private readonly ConcurrentDictionary<string, MoneyBackLedger> _moneyBack = new(StringComparer.Ordinal);

    public string Provider => ProviderName;

    public Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default)
    {
        string reference = request.ExistingTransactionReference ?? $"fake_pi_{request.PaymentId:N}";

        FakeIntent intent = _intents.GetOrAdd(reference, _ => new FakeIntent(request.Amount, request.Currency));

        return Task.FromResult(new GatewaySession(reference, $"{reference}{SecretSeparator}local", intent.State()));
    }

    public Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default) =>
        Task.FromResult(
            _intents.TryGetValue(transactionReference, out FakeIntent? intent)
                ? intent.State()
                : new GatewayPaymentState(GatewayPaymentStatus.AwaitingCustomer));

    public Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        if (!_intents.TryGetValue(transactionReference, out FakeIntent? intent))
        {
            return Task.FromResult(new GatewayPaymentState(GatewayPaymentStatus.Canceled));
        }

        lock (intent)
        {
            if (intent.Status != GatewayPaymentStatus.Succeeded)
            {
                intent.Status = GatewayPaymentStatus.Canceled;
            }

            return Task.FromResult(intent.State());
        }
    }

    public Task<GatewayRefundResult> RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default)
    {
        MoneyBackLedger ledger = _moneyBack.GetOrAdd(transactionReference, _ => new MoneyBackLedger());

        lock (ledger)
        {
            if (ledger.RefuseNext is { } refusal)
            {
                ledger.RefuseNext = null;
                return Task.FromResult(refusal);
            }

            if (ledger.Refunds.Find(r => r.RefundId == refundId) is not { } record)
            {
                record = new GatewayRefundRecord($"fake_re_{refundId:N}", refundId, amount, Failed: false);
                ledger.Refunds.Add(record);
            }

            return Task.FromResult(new GatewayRefundResult(GatewayRefundOutcome.Accepted, record.Reference));
        }
    }

    public Task<GatewayMoneyBack> GetMoneyBackAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        if (!_moneyBack.TryGetValue(transactionReference, out MoneyBackLedger? ledger))
        {
            return Task.FromResult(GatewayMoneyBack.None);
        }

        lock (ledger)
        {
            return Task.FromResult(new GatewayMoneyBack([.. ledger.Refunds], ledger.Dispute));
        }
    }

    /// <summary>Lets tests play what happens at a real gateway outside Evently.</summary>
    internal void Simulate(string transactionReference, Action<MoneyBackLedger> change)
    {
        MoneyBackLedger ledger = _moneyBack.GetOrAdd(transactionReference, _ => new MoneyBackLedger());

        lock (ledger)
        {
            change(ledger);
        }
    }

    internal sealed class MoneyBackLedger
    {
        public List<GatewayRefundRecord> Refunds { get; } = [];

        public GatewayDispute? Dispute { get; set; }

        public GatewayRefundResult? RefuseNext { get; set; }
    }

    public Task<bool> CompleteAsync(string transactionReference, bool approve, CancellationToken cancellationToken = default)
    {
        int separator = transactionReference.IndexOf(SecretSeparator, StringComparison.Ordinal);
        string reference = separator >= 0 ? transactionReference[..separator] : transactionReference;

        if (!_intents.TryGetValue(reference, out FakeIntent? intent))
        {
            return Task.FromResult(false);
        }

        lock (intent)
        {
            if (intent.Status is GatewayPaymentStatus.Canceled or GatewayPaymentStatus.Succeeded)
            {
                return Task.FromResult(false);
            }

            intent.Attempts++;
            intent.Status = approve ? GatewayPaymentStatus.Succeeded : GatewayPaymentStatus.Declined;

            return Task.FromResult(true);
        }
    }

    private sealed class FakeIntent(decimal amount, string currency)
    {
        public GatewayPaymentStatus Status { get; set; } = GatewayPaymentStatus.AwaitingCustomer;

        public int Attempts { get; set; }

        public GatewayPaymentState State() =>
            Status switch
            {
                GatewayPaymentStatus.Succeeded => new GatewayPaymentState(Status, amount, currency),
                GatewayPaymentStatus.Declined => new GatewayPaymentState(
                    Status,
                    FailureReason: "Your card was declined (simulated).",
                    AttemptReference: $"fake_attempt_{Attempts}"),
                _ => new GatewayPaymentState(Status)
            };
    }
}
