namespace Evently.Common.Domain.Organizations;

/// <summary>A person's role inside one organization.</summary>
public enum OrganizationRole
{
    Owner = 0,
    Manager = 1,
    Finance = 2,
    DoorStaff = 3
}

/// <summary>What an organization member is allowed to do. Checked on every Studio request.</summary>
public enum OrganizationCapability
{
    /// <summary>Read the organization's events and dashboards.</summary>
    View,

    /// <summary>Create and edit events, ticket tiers and event pages.</summary>
    ManageEvents,

    /// <summary>Create and deactivate promo codes.</summary>
    ManagePromotions,

    /// <summary>Scan tickets at the door.</summary>
    CheckIn,

    /// <summary>See sales and revenue.</summary>
    ViewSales,

    /// <summary>Refunds and payout settings.</summary>
    ManageFinance,

    /// <summary>Invite, change and remove members; edit the organization profile.</summary>
    ManageMembers
}

public static class OrganizationRoles
{
    private static readonly Dictionary<OrganizationRole, HashSet<OrganizationCapability>> Matrix = new()
    {
        [OrganizationRole.Owner] = [.. Enum.GetValues<OrganizationCapability>()],
        [OrganizationRole.Manager] =
        [
            OrganizationCapability.View,
            OrganizationCapability.ManageEvents,
            OrganizationCapability.ManagePromotions,
            OrganizationCapability.CheckIn,
            OrganizationCapability.ViewSales
        ],
        [OrganizationRole.Finance] =
        [
            OrganizationCapability.View,
            OrganizationCapability.ViewSales,
            OrganizationCapability.ManageFinance
        ],
        [OrganizationRole.DoorStaff] =
        [
            OrganizationCapability.View,
            OrganizationCapability.CheckIn
        ]
    };

    public static bool Allows(this OrganizationRole role, OrganizationCapability capability) =>
        Matrix.TryGetValue(role, out HashSet<OrganizationCapability>? capabilities) && capabilities.Contains(capability);

    public static IReadOnlyCollection<OrganizationCapability> CapabilitiesOf(OrganizationRole role) =>
        Matrix.TryGetValue(role, out HashSet<OrganizationCapability>? capabilities) ? capabilities : [];
}
