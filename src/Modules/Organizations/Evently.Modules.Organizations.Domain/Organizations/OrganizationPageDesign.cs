using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;

#pragma warning disable CA1054 // Organization landing URLs are stored as validated strings by design.

namespace Evently.Modules.Organizations.Domain.Organizations;

/// <summary>An organization landing page's visual identity and public header metadata.</summary>
public sealed record OrganizationPageDesign(
    EventPageDesign Page,
    OrganizationEventListStyle EventListStyle = OrganizationEventListStyle.Grid,
    string? LogoUrl = null,
    string? WebsiteUrl = null,
    string? Location = null)
{
    public const int MaxLocationLength = 120;

    public Result<OrganizationPageDesign> Normalize()
    {
        if (!Enum.IsDefined(EventListStyle))
        {
            return Result.Failure<OrganizationPageDesign>(OrganizationErrors.InvalidDesign);
        }

        Result<EventPageDesign> normalizedPage = Page.Normalize();
        if (normalizedPage.IsFailure)
        {
            return Result.Failure<OrganizationPageDesign>(normalizedPage.Error);
        }

        string? logo = null;
        if (!string.IsNullOrWhiteSpace(LogoUrl))
        {
            Result<MediaSource> logoResult = EventMedia.Parse(LogoUrl, EventMediaKind.Image);
            if (logoResult.IsFailure)
            {
                return Result.Failure<OrganizationPageDesign>(logoResult.Error);
            }

            logo = logoResult.Value.Url;
        }

        string? website = null;
        if (!string.IsNullOrWhiteSpace(WebsiteUrl))
        {
            Result<string> websiteResult = EventMedia.ParseHttpUrl(WebsiteUrl);
            if (websiteResult.IsFailure)
            {
                return Result.Failure<OrganizationPageDesign>(OrganizationErrors.InvalidWebsiteUrl);
            }

            website = websiteResult.Value;
        }

        string? location = string.IsNullOrWhiteSpace(Location) ? null : Location.Trim();
        if (location is { Length: > MaxLocationLength } || (location is not null && location.Any(char.IsControl)))
        {
            return Result.Failure<OrganizationPageDesign>(OrganizationErrors.InvalidLocation(MaxLocationLength));
        }

        return this with
        {
            Page = normalizedPage.Value,
            LogoUrl = logo,
            WebsiteUrl = website,
            Location = location
        };
    }
}
