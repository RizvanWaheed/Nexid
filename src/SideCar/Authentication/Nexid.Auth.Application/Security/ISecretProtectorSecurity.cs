namespace Nexid.Auth.Security;

/// <summary>Port for reversible encryption of stored secrets (implemented with ASP.NET Core Data Protection).</summary>
public interface ISecretProtectorSecurity
{
    string? Protect(string? plaintext);
    string? Unprotect(string? ciphertext);
}
