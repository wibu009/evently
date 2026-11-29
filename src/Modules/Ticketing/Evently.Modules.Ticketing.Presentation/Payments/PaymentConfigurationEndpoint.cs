using Evently.Common.Presentation.Endpoints;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Evently.Modules.Ticketing.Presentation.Payments;

internal sealed class PaymentConfigurationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("payments/config", (IPaymentClientConfigurationProvider provider) => Results.Ok(provider.Get()))
            .AllowAnonymous()
            .WithTags(Tags.Payments)
            .WithName("Get Payment Configuration")
            .Produces<PaymentClientConfiguration>(StatusCodes.Status200OK)
            .WithSummary("Browser-safe payment configuration")
            .WithDescription("The active gateway and its publishable key. Never contains secrets. Lets the web app switch keys without a rebuild.");
    }
}
