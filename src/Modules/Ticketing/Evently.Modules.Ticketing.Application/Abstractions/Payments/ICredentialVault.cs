using System.Security.Cryptography;
using System.Text;

namespace Evently.Modules.Ticketing.Application.Abstractions.Payments;

/// <summary>
/// Envelope-encryption vault for per-organization payment gateway secrets. Every secret payload is
/// encrypted with a fresh AES-256-GCM DEK wrapped by an external KEK and bound via AAD to the
/// owning organization, connection id, and provider so copied ciphertext cannot be decrypted elsewhere.
/// </summary>
public interface ICredentialVault
{
    string Protect(string plaintextJson, string aad);

    string Unprotect(string envelopeJson, string aad);

    string HashFingerprint(string rawIdentifier);

    static string BuildAad(Guid organizationId, Guid connectionId, string provider) =>
        $"{organizationId:N}:{connectionId:N}:{provider.Trim().ToLowerInvariant()}";

    static string ComputeSha256Hex(string input)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input.Trim()));
        return Convert.ToHexStringLower(bytes);
    }
}
