namespace Evently.Common.Domain.Organizations;

/// <summary>
/// The seller agreement version every seller must have accepted before taking payments. Shared so that each module
/// compares a seller's accepted version against the same value at the moment of the sale, instead of trusting a
/// "can sell" flag computed earlier. Bump it (and the text in the Events module) together.
/// </summary>
public static class SellerAgreementVersion
{
    public const string Current = "2026-11-29";
}
