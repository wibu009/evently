#pragma warning disable CA1054, CA1056 // Webhook URL is transported in JSON as a string by design.

using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Domain.Payments;

namespace Evently.Modules.Payments.Application.Payments.Connections;

public sealed record GatewayCredentialsInput(
    string? SecretKey,
    string? PublishableKey,
    string? WebhookSecret,
    string? ConnectedAccountId,
    string? ClientId,
    string? ApiKey,
    string? ChecksumKey,
    string? TerminalCode);

public sealed record PaymentConnectionResponse(
    Guid Id,
    Guid OrganizationId,
    string Provider,
    string Mode,
    string Status,
    string DisplayLabel,
    IReadOnlyList<string> SupportedCurrencies,
    string? PublishableKey,
    string? KeyHint,
    int KeyVersion,
    string WebhookUrl,
    DateTime? LastVerifiedAtUtc,
    string? LastError,
    DateTime? CooldownUntilUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    string? ExternalAccountId = null,
    string? PayoutDestination = null,
    bool WebhookAutoRegistered = false,
    DateTime? ActiveFromUtc = null);

public sealed record PaymentProviderOptionsResponse(bool StripeConnect, bool PayOs, bool Fake, string StripeMode);

public sealed record StripeConnectLinkResponse(Guid ConnectionId, string OnboardingUrl);

public sealed record GetPaymentProviderOptionsQuery(Guid ActorId, Guid OrganizationId)
    : IQuery<PaymentProviderOptionsResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

public sealed record StartStripeConnectCommand(Guid ActorId, Guid OrganizationId)
    : ICommand<StripeConnectLinkResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

public sealed record RefreshStripeConnectCommand(Guid ActorId, Guid OrganizationId, Guid ConnectionId)
    : ICommand<PaymentConnectionResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

public sealed record SyncConnectedAccountCommand(string AccountId) : ICommand;

public sealed record CreatePaymentConnectionCommand(
    Guid ActorId,
    Guid OrganizationId,
    PaymentConnectionProvider Provider,
    PaymentConnectionMode Mode,
    string DisplayLabel,
    IReadOnlyList<string> SupportedCurrencies,
    GatewayCredentialsInput Credentials) : ICommand<PaymentConnectionResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

public sealed record RotatePaymentConnectionCommand(
    Guid ActorId,
    Guid OrganizationId,
    Guid ConnectionId,
    GatewayCredentialsInput Credentials) : ICommand<PaymentConnectionResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

public sealed record VerifyPaymentConnectionCommand(
    Guid ActorId,
    Guid OrganizationId,
    Guid ConnectionId) : ICommand<PaymentConnectionResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

public sealed record DisablePaymentConnectionCommand(
    Guid ActorId,
    Guid OrganizationId,
    Guid ConnectionId) : ICommand, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

public sealed record GetOrganizationPaymentConnectionsQuery(
    Guid ActorId,
    Guid OrganizationId) : IQuery<IReadOnlyList<PaymentConnectionResponse>>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}
