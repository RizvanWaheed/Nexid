using Nexid.Auth.Security;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;

namespace Nexid.Auth.Persistence;

/// <summary>Encrypts secrets at rest (connector credentials, TOTP seeds, webhook keys) with the service key ring.</summary>
public sealed class SecretProtectorPersistence(IDataProtectionProvider provider) : ISecretProtectorSecurity
{
    private readonly IDataProtector _protector = provider.CreateProtector("Nexid.Secrets.v1");

    public string? Protect(string? plaintext) => string.IsNullOrEmpty(plaintext) ? null : _protector.Protect(plaintext);

    public string? Unprotect(string? ciphertext) => string.IsNullOrEmpty(ciphertext) ? null : _protector.Unprotect(ciphertext);
}
