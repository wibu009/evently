using Evently.Common.Application.Messaging;

namespace Evently.Modules.Events.Application.Discovery.RecordEventSales;

public sealed record RecordEventSalesCommand(Guid EventId, DateOnly Day, decimal Quantity) : ICommand;
