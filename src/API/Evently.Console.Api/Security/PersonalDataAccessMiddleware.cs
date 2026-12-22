using System.Globalization;
using Evently.Common.Domain;
using Evently.Common.Infrastructure.Authentication;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Microsoft.Extensions.Primitives;

namespace Evently.Console.Api.Security;

/// <summary>
/// Stands in front of every endpoint marked with <see cref="PersonalDataAccessMetadata"/>. It assumes the account may be in
/// the wrong hands: no reason, no quota left or no second person's approval means no data, and what is handed out is written
/// down first. Runs after authorization, so the caller is staff with a recent second factor.
/// </summary>
internal sealed class PersonalDataAccessMiddleware(RequestDelegate next)
{
    /// <summary>The written reason, percent-encoded (headers are ASCII). A header, so it stays out of URLs and access logs.</summary>
    public const string ReasonHeader = "X-Access-Reason";

    public const int MinReasonLength = 10;
    public const int MaxReasonLength = 500;
    private const int MaxResourceLength = 200;

    public async Task InvokeAsync(HttpContext context, StaffSecurityStore store, SecurityAlerts alerts)
    {
        PersonalDataAccessMetadata? metadata = context.GetEndpoint()?.Metadata.GetMetadata<PersonalDataAccessMetadata>();
        if (metadata is null)
        {
            await next(context);
            return;
        }

        string? reason = ReadReason(context.Request.Headers[ReasonHeader]);
        if (reason is null)
        {
            await RefuseAsync(context, StaffSecurityErrors.ReasonRequired);
            return;
        }

        string? resource = ResourceOf(context.Request, metadata.ResourceParameters);
        if (resource is null)
        {
            await RefuseAsync(context, StaffSecurityErrors.InvalidResource);
            return;
        }

        var attempt = new AccessAttempt(
            context.User.GetUserId(),
            metadata.Kind,
            metadata.Scope,
            resource,
            reason,
            context.Connection.RemoteIpAddress?.ToString());

        switch (await store.AuthorizeAccessAsync(attempt, context.RequestAborted))
        {
            case AccessDecision.Granted:
                if (metadata.Kind == PersonalDataAccessKind.Export)
                {
                    await alerts.SendAsync("Personal data exported", attempt);
                }

                await next(context);
                break;

            case AccessDecision.ApprovalMissing:
                await RefuseAsync(context, StaffSecurityErrors.ApprovalRequired);
                break;

            case AccessDecision.OverQuotaAndLocked:
                await alerts.SendAsync("Staff account locked: daily limit exceeded", attempt);
                await ForbiddenAsync(context, "Console.AccountLocked", "The daily limit was exceeded repeatedly, so this staff account is now locked.");
                break;

            default:
                await alerts.SendAsync("Daily limit for personal data reached", attempt);
                await ForbiddenAsync(context, "Console.QuotaExceeded", "Your daily limit for personal data is used up. Further attempts lock the account.");
                break;
        }
    }

    internal static string? ReadReason(StringValues header)
    {
        if (header.Count != 1 || header[0] is not { Length: > 0 and <= MaxReasonLength * 12 } encoded)
        {
            return null;
        }

        return NormalizeReason(Uri.UnescapeDataString(encoded));
    }

    /// <summary>Control characters become spaces, so a reason cannot fake extra lines in the log or in an alert mail.</summary>
    internal static string? NormalizeReason(string? reason)
    {
        if (reason is null)
        {
            return null;
        }

        string text = string.Concat(reason.Select(c => char.IsControl(c) ? ' ' : c)).Trim();

        return text.Length is >= MinReasonLength and <= MaxReasonLength ? text : null;
    }

    /// <summary>
    /// The accessed record as <c>name=value;name=value</c>. An approval matches this text exactly. A missing or repeated
    /// parameter is refused, because the endpoint could then read another value than the one approved.
    /// </summary>
    internal static string? ResourceOf(HttpRequest request, IReadOnlyList<string> parameters)
    {
        List<KeyValuePair<string, string>> values = [];
        foreach (string parameter in parameters)
        {
            string? value = ValueOf(request, parameter);
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            values.Add(new(parameter, value));
        }

        return FormatResource(values);
    }

    private static string? ValueOf(HttpRequest request, string parameter)
    {
        if (request.RouteValues.TryGetValue(parameter, out object? routeValue))
        {
            return Convert.ToString(routeValue, CultureInfo.InvariantCulture);
        }

        return request.Query[parameter] is { Count: 1 } query ? query[0] : null;
    }

    internal static string? FormatResource(IEnumerable<KeyValuePair<string, string>> values)
    {
        string resource = string.Join(';', values.Select(v => $"{v.Key}={v.Value.Trim()}")).ToUpperInvariant();

        return resource.Length is > 0 and <= MaxResourceLength ? resource : null;
    }

    private static Task RefuseAsync(HttpContext context, Error error) =>
        ApiResults.Problem(Result.Failure(error)).ExecuteAsync(context);

    private static Task ForbiddenAsync(HttpContext context, string code, string detail) =>
        Results.Problem(title: code, detail: detail, statusCode: StatusCodes.Status403Forbidden).ExecuteAsync(context);
}
