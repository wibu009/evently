using System.Text.Json;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Email;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Money;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Payments;
using FluentValidation;
using MediatR;

namespace Evently.Modules.Payments.Application.Payments.Connections;

internal static class PaymentConnectionMapper
{
    internal static string BuildCredentialsJson(PaymentConnectionProvider provider, GatewayCredentialsInput input)
    {
        return provider switch
        {
            PaymentConnectionProvider.Stripe => JsonSerializer.Serialize(new
            {
                secretKey = input.SecretKey?.Trim(),
                publishableKey = input.PublishableKey?.Trim(),
                webhookSecret = input.WebhookSecret?.Trim(),
                connectedAccountId = string.IsNullOrWhiteSpace(input.ConnectedAccountId) ? null : input.ConnectedAccountId.Trim()
            }),
            PaymentConnectionProvider.PayOs => JsonSerializer.Serialize(new
            {
                clientId = input.ClientId?.Trim(),
                apiKey = input.ApiKey?.Trim(),
                checksumKey = input.ChecksumKey?.Trim()
            }),
            PaymentConnectionProvider.VnPay => JsonSerializer.Serialize(new
            {
                terminalCode = input.TerminalCode?.Trim(),
                secretKey = input.SecretKey?.Trim()
            }),
            _ => JsonSerializer.Serialize(new
            {
                apiKey = string.IsNullOrWhiteSpace(input.ApiKey) ? "fake_live_key" : input.ApiKey.Trim(),
                webhookSecret = string.IsNullOrWhiteSpace(input.WebhookSecret) ? "whsec_fake_default" : input.WebhookSecret.Trim()
            })
        };
    }

    internal static string? ExtractSecretForHint(PaymentConnectionProvider provider, GatewayCredentialsInput input) =>
        provider switch
        {
            PaymentConnectionProvider.Stripe => input.SecretKey,
            PaymentConnectionProvider.PayOs => input.ApiKey,
            PaymentConnectionProvider.VnPay => input.SecretKey,
            _ => input.ApiKey ?? input.SecretKey
        };

    internal static string? MaskHint(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string trimmed = raw.Trim();
        if (trimmed.Length <= 8)
        {
            return $"...{trimmed[^Math.Min(4, trimmed.Length)..]}";
        }

        int prefixLen = Math.Min(8, trimmed.Length - 4);
        return $"{trimmed[..prefixLen]}...{trimmed[^4..]}";
    }

    internal static string? ExtractWebhookSecret(PaymentConnectionProvider provider, string credentialsJson)
    {
        using var doc = JsonDocument.Parse(credentialsJson);
        string prop = provider == PaymentConnectionProvider.PayOs ? "checksumKey" : "webhookSecret";
        return doc.RootElement.TryGetProperty(prop, out JsonElement element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;
    }

    internal static PaymentConnectionResponse ToResponse(PaymentConnection connection, IPaymentGatewayResolver resolver) =>
        new(
            connection.Id,
            connection.OrganizationId,
            PaymentConnection.ProviderKey(connection.Provider),
            connection.Mode.ToString(),
            connection.Status.ToString(),
            connection.DisplayLabel,
            connection.SupportedCurrencies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            connection.PublishableKey,
            connection.KeyHint,
            connection.KeyVersion,
            resolver.GetWebhookUrl(connection.Provider, connection.Id),
            connection.LastVerifiedAtUtc,
            connection.LastError,
            connection.CooldownUntilUtc,
            connection.CreatedAtUtc,
            connection.UpdatedAtUtc,
            connection.ExternalAccountId,
            connection.PayoutDestination,
            connection.WebhookAutoRegistered,
            connection.ActiveFromUtc);

    internal static async Task<bool> IsCooldownActiveAsync(
        IReadOnlyList<PaymentConnection> existing,
        IPaymentConnectionRepository connectionRepository,
        IPaymentGatewayResolver gatewayResolver,
        Guid organizationId,
        DateTime utcNow,
        CancellationToken cancellationToken) =>
        gatewayResolver.ConnectionChangeCooldownHours > 0 &&
        existing.Any(c => c.CooldownUntilUtc is not null && c.CooldownUntilUtc > utcNow) &&
        await connectionRepository.HasPublishedFutureEventsAsync(organizationId, utcNow, cancellationToken);

    /// <summary>
    /// When a gateway connected now may take orders. At once while nothing can be stolen (a new organization that never sold a
    /// ticket) or when the money keeps going to the account that received it last; otherwise after the waiting period, so the
    /// owners, who get an email, can cancel it. Until then the gateway in use keeps working.
    /// </summary>
    internal static async Task<DateTime> ActiveFromAsync(
        IReadOnlyList<PaymentConnection> existing,
        IPaymentConnectionRepository connectionRepository,
        IPaymentGatewayResolver gatewayResolver,
        Guid organizationId,
        PaymentConnectionProvider provider,
        string? merchantFingerprint,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (IsKnownMerchant(existing, provider, merchantFingerprint, utcNow))
        {
            return utcNow;
        }

        bool moneyAtStake = existing.Any(c => c.ActiveFromUtc is not null) ||
            await connectionRepository.HasReceivedPaymentsAsync(organizationId, cancellationToken);

        return moneyAtStake ? utcNow.AddHours(gatewayResolver.ConnectionChangeCooldownHours) : utcNow;
    }

    /// <summary>The account is the one that received the money of this provider last. A waiting or cancelled newcomer does not count.</summary>
    internal static bool IsKnownMerchant(
        IReadOnlyList<PaymentConnection> existing,
        PaymentConnectionProvider provider,
        string? merchantFingerprint,
        DateTime utcNow)
    {
        PaymentConnection? last = existing
            .Where(c => c.Provider == provider && WentLive(c, utcNow))
            .MaxBy(c => c.ActiveFromUtc);

        return last?.MerchantFingerprint is not null &&
            string.Equals(last.MerchantFingerprint, merchantFingerprint, StringComparison.Ordinal);
    }

    private static bool WentLive(PaymentConnection connection, DateTime utcNow) =>
        connection.ActiveFromUtc <= utcNow &&
        !(connection.Status == PaymentConnectionStatus.Disabled && connection.UpdatedAtUtc < connection.ActiveFromUtc);

    internal static async Task RegisterWebhookAsync(
        PaymentConnection connection,
        IPaymentGatewayResolver gatewayResolver,
        IUnitOfWork unitOfWork,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (connection.Provider is not (PaymentConnectionProvider.PayOs or PaymentConnectionProvider.Fake))
        {
            return;
        }

        WebhookRegistrationResult registration = await gatewayResolver.RegisterWebhookAsync(connection, cancellationToken);
        connection.RecordWebhookRegistration(registration.Registered, utcNow);
        connection.RecordPayoutDestination(registration.PayoutDestination, utcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    internal static async Task NotifySellerSecurityAsync(
        ISellerStore sellerStore,
        IEmailSender emailSender,
        Guid organizationId,
        string subject,
        string message,
        CancellationToken cancellationToken)
    {
        SellerSnapshot? seller = await sellerStore.GetAsync(organizationId, cancellationToken);
        if (seller is null || string.IsNullOrWhiteSpace(seller.BillingEmail))
        {
            return;
        }

        await emailSender.SendAsync(new EmailMessage(seller.BillingEmail, subject, message), cancellationToken);
    }
}

internal sealed class CreatePaymentConnectionCommandValidator : AbstractValidator<CreatePaymentConnectionCommand>
{
    public CreatePaymentConnectionCommandValidator()
    {
        RuleFor(x => x.OrganizationId).NotEmpty();
        RuleFor(x => x.DisplayLabel).NotEmpty().MaximumLength(PaymentConnection.MaxLabelLength);
        RuleFor(x => x.SupportedCurrencies).NotEmpty();
        RuleForEach(x => x.SupportedCurrencies)
            .Must(Currencies.IsSupported)
            .WithMessage("The currency is not supported");
        RuleFor(x => x.Credentials).NotNull();
    }
}

internal sealed class CreatePaymentConnectionCommandHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    ICredentialVault credentialVault,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreatePaymentConnectionCommand, PaymentConnectionResponse>
{
    public async Task<Result<PaymentConnectionResponse>> Handle(CreatePaymentConnectionCommand request, CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        if (request.Provider is PaymentConnectionProvider.Stripe or PaymentConnectionProvider.StripeConnect)
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.UseStripeConnect);
        }

        if (!gatewayResolver.IsProviderAvailable(request.Provider))
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.ProviderUnavailable);
        }

        IReadOnlyList<PaymentConnection> existing = await connectionRepository.GetByOrganizationAsync(request.OrganizationId, cancellationToken);
        if (existing.Any(c => c.IsWaiting(utcNow)))
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.ReplacementAlreadyWaiting);
        }

        string credentialsJson = PaymentConnectionMapper.BuildCredentialsJson(request.Provider, request.Credentials);

        GatewayVerificationResult verification = await gatewayResolver.VerifyCredentialsAsync(
            request.Provider,
            request.Mode,
            credentialsJson,
            cancellationToken);

        if (!verification.IsValid)
        {
            return Result.Failure<PaymentConnectionResponse>(
                PaymentConnectionErrors.VerificationFailed(verification.ErrorMessage ?? "Invalid credentials."));
        }

        if (existing.Any(c =>
                c.Status == PaymentConnectionStatus.Active &&
                c.Provider == request.Provider &&
                string.Equals(c.MerchantFingerprint, verification.MerchantFingerprint, StringComparison.Ordinal) &&
                request.SupportedCurrencies.Any(c.SupportsCurrency)))
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.DuplicateActiveConnection);
        }

        // Going back to the account in use before is always possible: it is how owners undo a change they did not make.
        if (!PaymentConnectionMapper.IsKnownMerchant(existing, request.Provider, verification.MerchantFingerprint, utcNow) &&
            await PaymentConnectionMapper.IsCooldownActiveAsync(
                existing, connectionRepository, gatewayResolver, request.OrganizationId, utcNow, cancellationToken))
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.CooldownActive);
        }

        DateTime activeFrom = await PaymentConnectionMapper.ActiveFromAsync(
            existing,
            connectionRepository,
            gatewayResolver,
            request.OrganizationId,
            request.Provider,
            verification.MerchantFingerprint,
            utcNow,
            cancellationToken);

        var connectionId = Guid.CreateVersion7();
        string providerKey = PaymentConnection.ProviderKey(request.Provider);
        string aad = ICredentialVault.BuildAad(request.OrganizationId, connectionId, providerKey);
        string encrypted = credentialVault.Protect(credentialsJson, aad);
        string? hint = PaymentConnectionMapper.MaskHint(PaymentConnectionMapper.ExtractSecretForHint(request.Provider, request.Credentials));

        Result<PaymentConnection> created = PaymentConnection.Create(
            connectionId,
            request.OrganizationId,
            request.Provider,
            request.Mode,
            request.DisplayLabel,
            request.SupportedCurrencies,
            request.Credentials.PublishableKey,
            hint,
            encrypted,
            verification.MerchantFingerprint,
            utcNow);

        if (created.IsFailure)
        {
            return Result.Failure<PaymentConnectionResponse>(created.Error);
        }

        DateTime? cooldownUntil = gatewayResolver.ConnectionChangeCooldownHours > 0
            ? utcNow.AddHours(gatewayResolver.ConnectionChangeCooldownHours)
            : null;
        created.Value.MarkVerified(utcNow, verification.MerchantFingerprint, cooldownUntil, activeFrom);

        connectionRepository.Insert(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await PaymentConnectionMapper.RegisterWebhookAsync(created.Value, gatewayResolver, unitOfWork, utcNow, cancellationToken);

        await PaymentConnectionMapper.NotifySellerSecurityAsync(
            sellerStore,
            emailSender,
            request.OrganizationId,
            $"Security notice: {providerKey.ToUpperInvariant()} payment gateway connected",
            $"A new {providerKey} ({request.Mode}) payment gateway connection ('{created.Value.DisplayLabel}', key {hint ?? "n/a"}) was connected to your organization at {utcNow:O} and takes payments from {activeFrom:O}. If you did not authorize this change, disable the connection in Evently Studio immediately.",
            cancellationToken);

        return PaymentConnectionMapper.ToResponse(created.Value, gatewayResolver);
    }
}

internal sealed class RotatePaymentConnectionCommandValidator : AbstractValidator<RotatePaymentConnectionCommand>
{
    public RotatePaymentConnectionCommandValidator()
    {
        RuleFor(x => x.OrganizationId).NotEmpty();
        RuleFor(x => x.ConnectionId).NotEmpty();
        RuleFor(x => x.Credentials).NotNull();
    }
}

internal sealed class RotatePaymentConnectionCommandHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    ICredentialVault credentialVault,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RotatePaymentConnectionCommand, PaymentConnectionResponse>
{
    public async Task<Result<PaymentConnectionResponse>> Handle(RotatePaymentConnectionCommand request, CancellationToken cancellationToken)
    {
        PaymentConnection? connection = await connectionRepository.GetAsync(request.ConnectionId, cancellationToken);
        if (connection is null || connection.OrganizationId != request.OrganizationId)
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.NotFound(request.ConnectionId));
        }

        if (connection.Provider == PaymentConnectionProvider.StripeConnect)
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.UseStripeConnect);
        }

        string newCredentialsJson = PaymentConnectionMapper.BuildCredentialsJson(connection.Provider, request.Credentials);

        GatewayVerificationResult verification = await gatewayResolver.VerifyCredentialsAsync(
            connection.Provider,
            connection.Mode,
            newCredentialsJson,
            cancellationToken);

        if (!verification.IsValid)
        {
            return Result.Failure<PaymentConnectionResponse>(
                PaymentConnectionErrors.VerificationFailed(verification.ErrorMessage ?? "Invalid credentials."));
        }

        if (connection.MerchantFingerprint is not null &&
            verification.MerchantFingerprint is not null &&
            !string.Equals(connection.MerchantFingerprint, verification.MerchantFingerprint, StringComparison.Ordinal))
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.MerchantChanged);
        }

        string providerKey = PaymentConnection.ProviderKey(connection.Provider);
        string aad = ICredentialVault.BuildAad(connection.OrganizationId, connection.Id, providerKey);

        string oldCredentialsJson = credentialVault.Unprotect(connection.EncryptedCredentials, aad);
        string? oldWebhookSecret = PaymentConnectionMapper.ExtractWebhookSecret(connection.Provider, oldCredentialsJson);
        string? previousWebhookEncrypted = string.IsNullOrWhiteSpace(oldWebhookSecret)
            ? null
            : credentialVault.Protect(oldWebhookSecret, $"{aad}:webhook-prev");

        string newEncrypted = credentialVault.Protect(newCredentialsJson, aad);
        string? hint = PaymentConnectionMapper.MaskHint(PaymentConnectionMapper.ExtractSecretForHint(connection.Provider, request.Credentials));

        DateTime utcNow = dateTimeProvider.UtcNow;
        Result rotated = connection.RotateCredentials(
            newEncrypted,
            request.Credentials.PublishableKey ?? connection.PublishableKey,
            hint,
            verification.MerchantFingerprint,
            previousWebhookEncrypted,
            utcNow);

        if (rotated.IsFailure)
        {
            return Result.Failure<PaymentConnectionResponse>(rotated.Error);
        }

        connection.MarkVerified(utcNow, verification.MerchantFingerprint);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await PaymentConnectionMapper.RegisterWebhookAsync(connection, gatewayResolver, unitOfWork, utcNow, cancellationToken);

        await PaymentConnectionMapper.NotifySellerSecurityAsync(
            sellerStore,
            emailSender,
            request.OrganizationId,
            $"Security notice: {providerKey.ToUpperInvariant()} gateway credentials rotated",
            $"Credentials for '{connection.DisplayLabel}' were rotated to version {connection.KeyVersion} at {utcNow:O}. The previous webhook signing secret remains valid for {PaymentConnection.WebhookSecretOverlapHours} hours.",
            cancellationToken);

        return PaymentConnectionMapper.ToResponse(connection, gatewayResolver);
    }
}

internal sealed class VerifyPaymentConnectionCommandHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver,
    ICredentialVault credentialVault,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ISender sender)
    : ICommandHandler<VerifyPaymentConnectionCommand, PaymentConnectionResponse>
{
    public async Task<Result<PaymentConnectionResponse>> Handle(VerifyPaymentConnectionCommand request, CancellationToken cancellationToken)
    {
        PaymentConnection? connection = await connectionRepository.GetAsync(request.ConnectionId, cancellationToken);
        if (connection is null || connection.OrganizationId != request.OrganizationId)
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.NotFound(request.ConnectionId));
        }

        if (connection.Status == PaymentConnectionStatus.Disabled)
        {
            return Result.Failure<PaymentConnectionResponse>(PaymentConnectionErrors.AlreadyDisabled);
        }

        if (connection.Provider == PaymentConnectionProvider.StripeConnect)
        {
            return await sender.Send(new RefreshStripeConnectCommand(request.ActorId, request.OrganizationId, connection.Id), cancellationToken);
        }

        string providerKey = PaymentConnection.ProviderKey(connection.Provider);
        string aad = ICredentialVault.BuildAad(connection.OrganizationId, connection.Id, providerKey);
        string credentialsJson = credentialVault.Unprotect(connection.EncryptedCredentials, aad);

        DateTime utcNow = dateTimeProvider.UtcNow;
        GatewayVerificationResult verification = await gatewayResolver.VerifyCredentialsAsync(
            connection.Provider,
            connection.Mode,
            credentialsJson,
            cancellationToken);

        if (!verification.IsValid)
        {
            connection.MarkNeedsAction(verification.ErrorMessage ?? "Dry-run check failed.", utcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Failure<PaymentConnectionResponse>(
                PaymentConnectionErrors.VerificationFailed(verification.ErrorMessage ?? "Dry-run check failed."));
        }

        connection.MarkVerified(utcNow, verification.MerchantFingerprint);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PaymentConnectionMapper.ToResponse(connection, gatewayResolver);
    }
}

internal sealed class DisablePaymentConnectionCommandHandler(
    IPaymentConnectionRepository connectionRepository,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DisablePaymentConnectionCommand>
{
    public async Task<Result> Handle(DisablePaymentConnectionCommand request, CancellationToken cancellationToken)
    {
        PaymentConnection? connection = await connectionRepository.GetAsync(request.ConnectionId, cancellationToken);
        if (connection is null || connection.OrganizationId != request.OrganizationId)
        {
            return Result.Failure(PaymentConnectionErrors.NotFound(request.ConnectionId));
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        Result disabled = connection.Disable(utcNow);
        if (disabled.IsFailure)
        {
            return disabled;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await PaymentConnectionMapper.NotifySellerSecurityAsync(
            sellerStore,
            emailSender,
            request.OrganizationId,
            $"Security notice: payment gateway '{connection.DisplayLabel}' disabled",
            $"Your payment gateway connection '{connection.DisplayLabel}' was disabled at {utcNow:O}.",
            cancellationToken);

        return Result.Success();
    }
}

internal sealed class GetOrganizationPaymentConnectionsQueryHandler(
    IPaymentConnectionRepository connectionRepository,
    IPaymentGatewayResolver gatewayResolver)
    : IQueryHandler<GetOrganizationPaymentConnectionsQuery, IReadOnlyList<PaymentConnectionResponse>>
{
    public async Task<Result<IReadOnlyList<PaymentConnectionResponse>>> Handle(
        GetOrganizationPaymentConnectionsQuery request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<PaymentConnection> connections = await connectionRepository.GetByOrganizationAsync(
            request.OrganizationId,
            cancellationToken);

        return connections
            .Select(c => PaymentConnectionMapper.ToResponse(c, gatewayResolver))
            .ToList();
    }
}
