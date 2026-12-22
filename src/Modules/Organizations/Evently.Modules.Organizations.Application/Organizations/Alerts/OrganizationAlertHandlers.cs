using Evently.Common.Application.Messaging;
using Evently.Common.Application.Privacy;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.Alerts;

internal sealed class OrganizationTeamChangedDomainEventHandler(IOrganizationRepository organizationRepository, OwnerAlerts alerts)
    : DomainEventHandler<OrganizationTeamChangedDomainEvent>
{
    public override async Task Handle(OrganizationTeamChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Organization? organization = await organizationRepository.GetAsync(domainEvent.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return;
        }

        string who = domainEvent.Email;
        string by = organization.Members.FirstOrDefault(m => m.UserId == domainEvent.ChangedBy)?.Email ?? "a former member";
        (string subject, string message) = domainEvent.Change switch
        {
            TeamChange.Invited => (
                "Somebody was invited to your team",
                $"{by} invited {who} as {Name(domainEvent.Role)}."),
            TeamChange.RoleChanged => (
                "A role in your team changed",
                $"{who} is now {Name(domainEvent.Role)}. Changed by {by}."),
            TeamChange.Removed => (
                "Somebody left your team",
                $"{who} no longer has access. Removed by {by}."),
            TeamChange.OwnerExitScheduled => (
                "An owner is about to lose access",
                $"{by} asked to {(domainEvent.Role is null ? $"remove the owner {who}" : $"make the owner {who} {Name(domainEvent.Role)}")}. " +
                $"It happens on {OwnerAlerts.At(domainEvent.EffectiveAtUtc ?? domainEvent.OccurredOnUtc)}. Until then every owner can cancel it on the Team page."),
            _ => (
                "The change of an owner was cancelled",
                $"{who} stays an owner. Cancelled by {by}.")
        };

        // An invitation is not announced to the invited address: anybody can type one in.
        string[] affected = domainEvent.Change == TeamChange.Invited ? [] : [who];
        await alerts.SendAsync(organization, subject, message, "team", affected, cancellationToken);
    }

    private static string Name(OrganizationRole? role) => role switch
    {
        OrganizationRole.Owner => "an owner",
        OrganizationRole.Manager => "a manager",
        OrganizationRole.Finance => "a finance member",
        _ => "door staff"
    };
}

internal sealed class OrganizationBillingEmailChangedDomainEventHandler(IOrganizationRepository organizationRepository, OwnerAlerts alerts)
    : DomainEventHandler<OrganizationBillingEmailChangedDomainEvent>
{
    public override async Task Handle(OrganizationBillingEmailChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Organization? organization = await organizationRepository.GetAsync(domainEvent.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return;
        }

        await alerts.SendAsync(
            organization,
            "Your billing email changed",
            $"Bills and payment notices now go to {PersonalDataMask.Email(domainEvent.NewEmail)} instead of {PersonalDataMask.Email(domainEvent.PreviousEmail)}.",
            "legal",
            [domainEvent.PreviousEmail, domainEvent.NewEmail],
            cancellationToken);
    }
}

/// <summary>The Payments module reports a change of where the ticket money goes.</summary>
public sealed record AlertPaymentConnectionChangedCommand(Guid OrganizationId, int Alert, string DisplayLabel, DateTime? ActiveFromUtc, DateTime OccurredOnUtc)
    : ICommand;

internal sealed class AlertPaymentConnectionChangedCommandHandler(IOrganizationRepository organizationRepository, OwnerAlerts alerts)
    : ICommandHandler<AlertPaymentConnectionChangedCommand>
{
    private const int Connected = 0;
    private const int KeysReplaced = 1;

    public async Task<Result> Handle(AlertPaymentConnectionChangedCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Success();
        }

        bool waits = request.ActiveFromUtc > request.OccurredOnUtc.AddMinutes(1);
        (string subject, string message) = request.Alert switch
        {
            Connected when waits => (
                "Your ticket money is about to go to another account",
                $"The payment gateway \"{request.DisplayLabel}\" was connected. It takes over on {OwnerAlerts.At(request.ActiveFromUtc!.Value)}; " +
                "until then every owner can cancel it on the Payments page, and your current gateway keeps working."),
            Connected => (
                "A payment gateway was connected",
                $"The payment gateway \"{request.DisplayLabel}\" was connected and receives your ticket money from now on."),
            KeysReplaced => (
                "The keys of your payment gateway were replaced",
                $"New keys were set for \"{request.DisplayLabel}\". The money still goes to the same account."),
            _ => (
                "A payment gateway was disabled",
                $"The payment gateway \"{request.DisplayLabel}\" was disabled and takes no new payments.")
        };

        await alerts.SendAsync(organization, subject, message, "payments", alsoTo: null, cancellationToken);

        return Result.Success();
    }
}
