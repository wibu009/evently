using System.Security.Cryptography;
using System.Text;
using Evently.Common.Domain;

namespace Evently.Modules.Organizations.Domain.BlockedIdentities;

public enum BlockedIdentityKind
{
    TaxId = 0,
    BillingEmail = 1,
    OwnerUserId = 2,
    MerchantFingerprint = 3
}

public static class BlockedIdentityErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("Organizations.BlockedIdentityNotFound", $"Blocked identity {id} was not found");
}

public sealed class BlockedIdentity : Entity
{
    private BlockedIdentity()
    {
    }

    public Guid Id { get; private init; }

    public BlockedIdentityKind Kind { get; private init; }

    public string ValueHash { get; private init; } = string.Empty;

    public string MaskedHint { get; private init; } = string.Empty;

    public Guid? SourceOrganizationId { get; private init; }

    public string Reason { get; private init; } = string.Empty;

    public Guid BlockedBy { get; private init; }

    public DateTime BlockedAtUtc { get; private init; }

    public bool IsActive { get; private set; }

    public static BlockedIdentity Create(
        BlockedIdentityKind kind,
        string rawValue,
        Guid? sourceOrganizationId,
        string reason,
        Guid blockedBy,
        DateTime utcNow)
    {
        string normalized = Normalize(kind, rawValue);
        string hint = normalized.Length <= 4
            ? "****"
            : $"{normalized[..2]}***{normalized[^2..]}";

        return new BlockedIdentity
        {
            Id = Guid.CreateVersion7(),
            Kind = kind,
            ValueHash = ComputeHash(kind, rawValue),
            MaskedHint = hint,
            SourceOrganizationId = sourceOrganizationId,
            Reason = reason.Trim().Length > 300 ? reason.Trim()[..300] : reason.Trim(),
            BlockedBy = blockedBy,
            BlockedAtUtc = utcNow,
            IsActive = true
        };
    }

    public void Deactivate() => IsActive = false;

    public static string ComputeHash(BlockedIdentityKind kind, string rawValue)
    {
        string normalized = $"{kind}:{Normalize(kind, rawValue)}";
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexStringLower(hash);
    }

    private static string Normalize(BlockedIdentityKind kind, string rawValue) =>
        kind == BlockedIdentityKind.OwnerUserId
            ? rawValue.Trim().ToLowerInvariant()
            : rawValue.Trim().ToUpperInvariant();
}

public interface IBlockedIdentityRepository
{
    Task<BlockedIdentity?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> IsBlockedAsync(BlockedIdentityKind kind, string rawValue, CancellationToken cancellationToken = default);

    void Insert(BlockedIdentity identity);
}
