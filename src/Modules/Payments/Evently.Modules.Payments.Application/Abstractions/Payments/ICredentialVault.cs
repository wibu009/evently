using System.Security.Cryptography;
using System.Text;

namespace Evently.Modules.Payments.Application.Abstractions.Payments;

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
