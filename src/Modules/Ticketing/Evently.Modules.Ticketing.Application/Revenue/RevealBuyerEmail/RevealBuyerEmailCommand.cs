using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Orders;

namespace Evently.Modules.Ticketing.Application.Revenue.RevealBuyerEmail;

/// <summary>
/// Shows the email address of one buyer. A command although it changes nothing: every use belongs in the audit log, so a stolen
/// organizer account cannot quietly collect the customers.
/// </summary>
public sealed record RevealBuyerEmailCommand(Guid ActorId, Guid OrganizationId, Guid OrderId)
    : ICommand<BuyerEmailResponse>, IOrganizationScoped, IAuditTarget
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;

    public Guid AuditTargetId => OrderId;
}

public sealed record BuyerEmailResponse(string Email);

internal sealed class RevealBuyerEmailCommandHandler(IDbConnectionFactory dbConnectionFactory)
    : ICommandHandler<RevealBuyerEmailCommand, BuyerEmailResponse>
{
    public async Task<Result<BuyerEmailResponse>> Handle(RevealBuyerEmailCommand request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT c.email
            FROM ticketing.orders o
            JOIN ticketing.customers c ON c.id = o.customer_id
            WHERE o.id = @OrderId AND o.organization_id = @OrganizationId
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        string? email = await connection.QuerySingleOrDefaultAsync<string>(
            new CommandDefinition(sql, new { request.OrderId, request.OrganizationId }, cancellationToken: cancellationToken));

        return email is null
            ? Result.Failure<BuyerEmailResponse>(OrderErrors.NotFound(request.OrderId))
            : new BuyerEmailResponse(email);
    }
}
