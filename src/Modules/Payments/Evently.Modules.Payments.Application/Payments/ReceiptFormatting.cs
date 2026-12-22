namespace Evently.Modules.Payments.Application.Payments;

internal static class ReceiptFormatting
{
    internal static string ReceiptNumber(DateTime createdAtUtc, Guid orderId) =>
        $"EV-{createdAtUtc:yyyy}-{orderId.ToString("N")[^8..].ToUpperInvariant()}";
}
