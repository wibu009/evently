using Evently.Common.Application.Messaging;

namespace Evently.Modules.Ticketing.Application.Events.RefundPaymentsForEvent;

public sealed record RefundPaymentsForEventCommand(Guid EventId) : ICommand;
