using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Revenue.GetPlatformRevenue;

internal sealed class GetPlatformRevenueQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetPlatformRevenueQuery, IReadOnlyList<PlatformRevenueResponse>>
{
    public async Task<Result<IReadOnlyList<PlatformRevenueResponse>>> Handle(GetPlatformRevenueQuery request, CancellationToken cancellationToken)
    {
        var from = new DateTime(request.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        const string sql =
            """
            SELECT organization_id AS OrganizationId, currency AS Currency, SUM(gross) AS Gross, SUM(fee) AS Fees,
                   SUM(quantity) AS TicketsSold, COUNT(DISTINCT order_id)::int AS Orders
            FROM ticketing.revenue_ledger
            WHERE occurred_at_utc >= @From AND occurred_at_utc < @To
            GROUP BY organization_id, currency
            ORDER BY SUM(fee) DESC
            LIMIT 500
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IEnumerable<PlatformRevenueResponse> rows = await connection.QueryAsync<PlatformRevenueResponse>(
            new CommandDefinition(sql, new { From = from, To = from.AddYears(1) }, cancellationToken: cancellationToken));

        return rows.AsList();
    }
}
