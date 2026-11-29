using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Payments.ApplyGatewayState;
using Evently.Modules.Ticketing.Application.Payments.ReconcilePayment;
using Evently.Modules.Ticketing.Application.Payments.StartPayment;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Ticketing.Presentation.Payments;

/// <summary>
/// Local development only. Answers 404 unless the fake gateway is configured — which the
/// payment options validator forbids outside the Development environment.
/// </summary>
internal sealed class SimulatePaymentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("orders/{id:guid}/payment/simulate", HandleAsync)
            .RequireAuthorization(Permissions.CreateOrder)
            .RequireAuthorization(AppPolicies.Customer)
            .ExcludeFromDescription()
            .WithName("Simulate Payment");
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        Request request,
        ICurrentActor actor,
        ISender sender,
        IServiceProvider services,
        CancellationToken cancellationToken)
    {
        IPaymentSimulator? simulator = services.GetService<IPaymentSimulator>();
        if (simulator is null)
        {
            return Results.NotFound();
        }

        Result<PaymentSessionResponse> session = await sender.Send(new StartPaymentCommand(id, actor.Id), cancellationToken);
        if (session.IsFailure)
        {
            return ApiResults.Problem(session);
        }

        await simulator.CompleteAsync(session.Value.ClientSecret, request.Approve, cancellationToken);

        Result<PaymentStatusResponse> result = await sender.Send(
            new ReconcilePaymentCommand(OrderId: id, CustomerId: actor.Id),
            cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }

    internal sealed record Request(bool Approve);
}
