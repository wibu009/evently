using System.Text.Json;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Email;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;

namespace Evently.Modules.Payments.Application.Payments.Connections;

internal static class StripeConnectSync
{
    /// <summary>Everything Evently sells in, except VND: Stripe has no Vietnamese accounts, payOS takes those payments.</summary>
    internal static readonly string[] Currencies = [.. Common.Domain.Money.Currencies.All.Select(c => c.Code).Where(c => c != "VND")];

    internal static async Task ApplyAsync(
        PaymentConnection connection,
        ConnectedAccountState account,
        IPaymentConnectionRepository connectionRepository,
        IPaymentGatewayResolver gatewayResolver,
        ISellerStore sellerStore,
        IEmailSender emailSender,
        IUnitOfWork unitOfWork,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        bool wasActive = connection.Status == PaymentConnectionStatus.Active;
        connection.RecordPayoutDestination(account.PayoutDestination ?? account.DisplayName, utcNow);

        // Accounts connected before Evently sold in more currencies.
        connection.UpdateSupportedCurrencies(Currencies, utcNow);

        if (account.ChargesEnabled)
        {
            if (!wasActive)
            {
                DateTime? cooldownUntil = gatewayResolver.ConnectionChangeCooldownHours > 0
                    ? utcNow.AddHours(gatewayResolver.ConnectionChangeCooldownHours)
                    : null;
                IReadOnlyList<PaymentConnection> others =
                    [.. (await connectionRepository.GetByOrganizationAsync(connection.OrganizationId, cancellationToken)).Where(c => c.Id != connection.Id)];
                DateTime activeFrom = await PaymentConnectionMapper.ActiveFromAsync(
                    others,
                    connectionRepository,
                    gatewayResolver,
                    connection.OrganizationId,
                    connection.Provider,
                    connection.MerchantFingerprint,
                    utcNow,
                    cancellationToken);
                connection.MarkVerified(utcNow, cooldownUntilUtc: cooldownUntil, activeFromUtc: activeFrom);
            }
        }
        else if (wasActive)
        {
            connection.MarkNeedsAction(Missing("Stripe paused payments on this account", account.CurrentlyDue), utcNow);
        }
        else
        {
            connection.MarkAwaitingSeller(Missing("Finish setting up your account on Stripe", account.CurrentlyDue), utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (account.ChargesEnabled && !wasActive)
        {
            await PaymentConnectionMapper.NotifySellerSecurityAsync(
                sellerStore,
                emailSender,
                connection.OrganizationId,
                "Security notice: Stripe account connected",
                $"Your Stripe account ({account.DisplayName ?? account.AccountId}) was connected to Evently at {utcNow:O}. Ticket money goes straight to it from {connection.ActiveFromUtc:O}. If you did not do this, disable the connection in Evently Studio immediately.",
                cancellationToken);
        }
    }

    private static string Missing(string lead, IReadOnlyList<string> due) =>
        due.Count == 0 ? $"{lead}." : $"{lead}: {string.Join(", ", due.Take(5).Select(Humanize))}.";

    private static string Humanize(string requirement) =>
        requirement.Replace("individual.", string.Empty, StringComparison.Ordinal)
            .Replace("company.", string.Empty, StringComparison.Ordinal)
            .Replace('_', ' ')
            .Replace('.', ' ');
}

internal sealed class GetPaymentProviderOptionsQueryHandler(
    IPaymentGatewayResolver gatewayResolver,
    IConnectedAccountOnboarding onboarding)
    : IQueryHandler<GetPaymentProviderOptionsQuery, PaymentProviderOptionsResponse>
{
    public Task<Result<PaymentProviderOptionsResponse>> Handle(GetPaymentProviderOptionsQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(Result.Success(new PaymentProviderOptionsResponse(
            onboarding.IsAvailable,
            gatewayResolver.IsProviderAvailable(PaymentConnectionProvider.PayOs),
            gatewayResolver.IsProviderAvailable(PaymentConnectionProvider.Fake),
            onboarding.Mode.ToString())));
}

internal sealed class StartStripeConnectCommandHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IConnectedAccountOnboarding onboarding,
    ICredentialVault credentialVault,
    ISellerStore sellerStore,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<StartStripeConnectCommand, StripeConnectLinkResponse>
{
    public async Task<Result<StripeConnectLinkResponse>> Handle(StartStripeConnectCommand request, CancellationToken cancellationToken)
    {
        if (!onboarding.IsAvailable)
        {
            return Result.Failure<StripeConnectLinkResponse>(PaymentConnectionErrors.ProviderUnavailable);
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        IReadOnlyList<PaymentConnection> existing = await connectionRepository.GetByOrganizationAsync(request.OrganizationId, cancellationToken);

        PaymentConnection? current = existing.FirstOrDefault(c =>
            c.Provider == PaymentConnectionProvider.StripeConnect && c.Status != PaymentConnectionStatus.Disabled);

        if (current is { Status: PaymentConnectionStatus.Active })
        {
            return Result.Failure<StripeConnectLinkResponse>(PaymentConnectionErrors.DuplicateActiveConnection);
        }

        if (current is null)
        {
            if (existing.Any(c => c.IsWaiting(utcNow)))
            {
                return Result.Failure<StripeConnectLinkResponse>(PaymentConnectionErrors.ReplacementAlreadyWaiting);
            }

            if (await PaymentConnectionMapper.IsCooldownActiveAsync(
                    existing, connectionRepository, gatewayResolver, request.OrganizationId, utcNow, cancellationToken))
            {
                return Result.Failure<StripeConnectLinkResponse>(PaymentConnectionErrors.CooldownActive);
            }

            SellerSnapshot? seller = await sellerStore.GetAsync(request.OrganizationId, cancellationToken);
            string accountId = await onboarding.CreateAccountAsync(request.OrganizationId, seller, cancellationToken);

            var connectionId = Guid.CreateVersion7();
            string providerKey = PaymentConnection.ProviderKey(PaymentConnectionProvider.StripeConnect);
            string encrypted = credentialVault.Protect(
                JsonSerializer.Serialize(new { connectedAccountId = accountId }),
                ICredentialVault.BuildAad(request.OrganizationId, connectionId, providerKey));

            Result<PaymentConnection> created = PaymentConnection.Create(
                connectionId,
                request.OrganizationId,
                PaymentConnectionProvider.StripeConnect,
                onboarding.Mode,
                "Stripe",
                StripeConnectSync.Currencies,
                publishableKey: null,
                PaymentConnectionMapper.MaskHint(accountId),
                encrypted,
                ICredentialVault.ComputeSha256Hex($"stripe:{accountId}"),
                utcNow,
                accountId);

            if (created.IsFailure)
            {
                return Result.Failure<StripeConnectLinkResponse>(created.Error);
            }

            created.Value.MarkAwaitingSeller("Finish setting up your account on Stripe.", utcNow);
            connectionRepository.Insert(created.Value);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            current = created.Value;
        }

        string url = await onboarding.CreateOnboardingLinkAsync(current.ExternalAccountId!, current.Id, cancellationToken);

        return new StripeConnectLinkResponse(current.Id, url);
    }
}

internal sealed class RefreshStripeConnectCommandHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IConnectedAccountOnboarding onboarding,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RefreshStripeConnectCommand, PaymentConnectionResponse>
{
    public async Task<Result<PaymentConnectionResponse>> Handle(RefreshStripeConnectCommand request, CancellationToken cancellationToken)
    {
        PaymentConnection? connection = await connectionRepository.GetAsync(request.ConnectionId, cancellationToken);
        if (connection is null || connection.OrganizationId != request.OrganizationId)
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.NotFound(request.ConnectionId));
        }

        if (connection.Provider != PaymentConnectionProvider.StripeConnect || connection.ExternalAccountId is null)
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.NotAStripeConnection);
        }

        if (connection.Status == PaymentConnectionStatus.Disabled)
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.AlreadyDisabled);
        }

        ConnectedAccountState account = await onboarding.GetAccountAsync(connection.ExternalAccountId, cancellationToken);
        await StripeConnectSync.ApplyAsync(
            connection, account, connectionRepository, gatewayResolver, sellerStore, emailSender, unitOfWork, dateTimeProvider.UtcNow, cancellationToken);

        return PaymentConnectionMapper.ToResponse(connection, gatewayResolver);
    }
}

internal sealed class SyncConnectedAccountCommandHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    IConnectedAccountOnboarding onboarding,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<SyncConnectedAccountCommand>
{
    public async Task<Result> Handle(SyncConnectedAccountCommand request, CancellationToken cancellationToken)
    {
        PaymentConnection? connection = await connectionRepository.GetByExternalAccountAsync(request.AccountId, cancellationToken);
        if (connection is null)
        {
            return Result.Success();
        }

        ConnectedAccountState account = await onboarding.GetAccountAsync(request.AccountId, cancellationToken);
        await StripeConnectSync.ApplyAsync(
            connection, account, connectionRepository, gatewayResolver, sellerStore, emailSender, unitOfWork, dateTimeProvider.UtcNow, cancellationToken);

        return Result.Success();
    }
}
