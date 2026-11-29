using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Infrastructure.Payments.Vault;

/// <summary>
/// AES-256-GCM envelope encryption. Each secret payload gets a random 256-bit DEK; the DEK
/// is wrapped with the external master key (KEK) from configuration. Both wrapping and payload
/// encryption bind the AAD (<c>organizationId:connectionId:provider</c>), so moving ciphertext
/// across rows or organizations fails authentication.
/// </summary>
internal sealed class AesGcmEnvelopeCredentialVault(IOptions<PaymentsOptions> options, IHostEnvironment environment) : ICredentialVault
{
    private const int KeyBytes = 32;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;

    // Deterministic development-only fallback KEK when none is configured in Development.
    private static readonly byte[] DevFallbackKey = SHA256.HashData(
        "evently-development-only-master-key-do-not-use-in-prod"u8);

    public string Protect(string plaintextJson, string aad)
    {
        byte[] kek = ResolveKek();
        byte[] dek = RandomNumberGenerator.GetBytes(KeyBytes);
        byte[] aadBytes = Encoding.UTF8.GetBytes(aad);
        byte[] dekAadBytes = Encoding.UTF8.GetBytes($"dek:{aad}");

        try
        {
            byte[] dekNonce = RandomNumberGenerator.GetBytes(NonceBytes);
            byte[] wrappedDek = new byte[KeyBytes];
            byte[] dekTag = new byte[TagBytes];

            using (var kekGcm = new AesGcm(kek, TagBytes))
            {
                kekGcm.Encrypt(dekNonce, dek, wrappedDek, dekTag, dekAadBytes);
            }

            byte[] plainBytes = Encoding.UTF8.GetBytes(plaintextJson);
            byte[] dataNonce = RandomNumberGenerator.GetBytes(NonceBytes);
            byte[] cipherBytes = new byte[plainBytes.Length];
            byte[] dataTag = new byte[TagBytes];

            try
            {
                using var dekGcm = new AesGcm(dek, TagBytes);
                dekGcm.Encrypt(dataNonce, plainBytes, cipherBytes, dataTag, aadBytes);

                var envelope = new EnvelopePayload(
                    1,
                    Convert.ToBase64String(dekNonce),
                    Convert.ToBase64String(wrappedDek),
                    Convert.ToBase64String(dekTag),
                    Convert.ToBase64String(dataNonce),
                    Convert.ToBase64String(cipherBytes),
                    Convert.ToBase64String(dataTag));

                return JsonSerializer.Serialize(envelope);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plainBytes);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dek);
            CryptographicOperations.ZeroMemory(kek);
        }
    }

    public string Unprotect(string envelopeJson, string aad)
    {
        EnvelopePayload envelope = JsonSerializer.Deserialize<EnvelopePayload>(envelopeJson)
            ?? throw new CryptographicException("Invalid credential envelope.");

        if (envelope.V != 1)
        {
            throw new CryptographicException($"Unsupported envelope version {envelope.V}.");
        }

        byte[] kek = ResolveKek();
        byte[] dek = new byte[KeyBytes];
        byte[] aadBytes = Encoding.UTF8.GetBytes(aad);
        byte[] dekAadBytes = Encoding.UTF8.GetBytes($"dek:{aad}");

        try
        {
            byte[] dekNonce = Convert.FromBase64String(envelope.DekNonce);
            byte[] wrappedDek = Convert.FromBase64String(envelope.WrappedDek);
            byte[] dekTag = Convert.FromBase64String(envelope.DekTag);

            using (var kekGcm = new AesGcm(kek, TagBytes))
            {
                kekGcm.Decrypt(dekNonce, wrappedDek, dekTag, dek, dekAadBytes);
            }

            byte[] dataNonce = Convert.FromBase64String(envelope.DataNonce);
            byte[] cipherBytes = Convert.FromBase64String(envelope.Cipher);
            byte[] dataTag = Convert.FromBase64String(envelope.DataTag);
            byte[] plainBytes = new byte[cipherBytes.Length];

            try
            {
                using var dekGcm = new AesGcm(dek, TagBytes);
                dekGcm.Decrypt(dataNonce, cipherBytes, dataTag, plainBytes, aadBytes);

                return Encoding.UTF8.GetString(plainBytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plainBytes);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dek);
            CryptographicOperations.ZeroMemory(kek);
        }
    }

    public string HashFingerprint(string rawIdentifier) => ICredentialVault.ComputeSha256Hex(rawIdentifier);

    private byte[] ResolveKek()
    {
        string configured = options.Value.Vault.MasterKeyBase64;
        if (string.IsNullOrWhiteSpace(configured))
        {
            // The fallback key is public (it is in the source), so it may only ever protect local test data.
            return environment.IsDevelopment()
                ? [.. DevFallbackKey]
                : throw new InvalidOperationException("Ticketing:Payments:Vault:MasterKeyBase64 is not configured.");
        }

        byte[] key = Convert.FromBase64String(configured.Trim());
        if (key.Length != KeyBytes)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new InvalidOperationException("Ticketing:Payments:Vault:MasterKeyBase64 must decode to 32 bytes (256 bits).");
        }

        return key;
    }

    private sealed record EnvelopePayload(
        int V,
        string DekNonce,
        string WrappedDek,
        string DekTag,
        string DataNonce,
        string Cipher,
        string DataTag);
}
