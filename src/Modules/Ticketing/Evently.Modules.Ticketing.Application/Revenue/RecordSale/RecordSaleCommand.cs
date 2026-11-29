using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordSale;

/// <summary>Books a paid order into its organization's revenue ledger (idempotent).</summary>
public sealed record RecordSaleCommand(Guid OrderId) : ICommand;
