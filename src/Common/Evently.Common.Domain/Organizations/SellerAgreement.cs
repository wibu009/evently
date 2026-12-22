namespace Evently.Common.Domain.Organizations;

/// <summary>Whether the seller of record is a private person or a registered business.</summary>
public enum SellerEntityType
{
    Individual = 0,
    Business = 1
}

/// <summary>
/// The marketplace terms every seller accepts before taking payments. The server owns the text: Studio displays what
/// this returns, and an acceptance records the SHA-256 of exactly this text, so the evidence shows what was agreed to.
/// DRAFT: to be reviewed by counsel (Vietnam and the main seller countries) before launch.
/// </summary>
public static class SellerAgreement
{
    /// <summary>Sellers who accepted an older version must accept again before selling paid tickets.</summary>
    public const string CurrentVersion = SellerAgreementVersion.Current;

    public static readonly IReadOnlyList<SellerAgreementClause> Clauses =
    [
        new("You are the seller",
            "Tickets are sold by you, the organizer, to fans. Evently runs the marketplace and collects payment on your behalf; it is not the seller, promoter or organizer of your events. Receipts are issued in your legal name."),
        new("Your taxes and paperwork",
            "You declare and pay the taxes due on your ticket sales in every country where they arise, and you issue any invoices your local law requires. Where the law obliges Evently to withhold tax on your behalf (for example for individual sellers in Vietnam), Evently withholds it, files it and gives you a statement of what was withheld."),
        new("Your event, your responsibility",
            "Licences, permits, venue agreements, insurance, safety, age limits and accessibility are yours to arrange. You describe the event truthfully, including what each ticket tier and perk includes."),
        new("Accurate legal details",
            "The legal name, country, tax number and address you enter are true and kept up to date. Changing the legal identity requires accepting this agreement again. Evently may verify these details and may pause sales or payouts while they are missing, unverifiable or false."),
        new("Refunds and disputes",
            "You honour refunds under your stated policy and the consumer law that applies. Cancelled events are refunded to fans automatically. Chargebacks and disputes on your sales are your liability; Evently returns its fee pro rata on refunds."),
        new("Evently's fee",
            "Evently charges the published platform fee on paid tickets and invoices you for it. Your statements show every sale, refund and fee line."),
        new("Prohibited events and sanctions",
            "No unlawful events. You are not a sanctioned person and do not sell to sanctioned destinations. Evently may remove listings and suspend organizations that break these terms."),
        new("Records",
            "Evently keeps transaction records for as long as the law requires (at least 10 years for accounting records in Vietnam) and gives you statements and exports of your sales.")
    ];

    /// <summary>SHA-256 (hex) of the canonical text: version, then each clause title and body on their own lines.</summary>
    public static readonly string TextSha256 = Hash();

    private static string Hash()
    {
        System.Text.StringBuilder text = new System.Text.StringBuilder().Append(CurrentVersion).Append('\n');
        foreach (SellerAgreementClause clause in Clauses)
        {
            text.Append(clause.Title).Append('\n').Append(clause.Body).Append("\n\n");
        }

        byte[] digest = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text.ToString()));
        return Convert.ToHexStringLower(digest);
    }
}

public sealed record SellerAgreementClause(string Title, string Body);
