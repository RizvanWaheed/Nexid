using System.Security.Cryptography;
using Nexid.Bio.Contracts;

namespace Nexid.Bio.Abstractions;

public interface ITemplateProtectorAbstractions
{
    string ActiveKeyId { get; }

    ProtectedTemplateContracts Protect(ReadOnlySpan<byte> template, TemplateBindingContracts binding);

    /// <exception cref="CryptographicException">Tampered data, wrong binding or unknown key.</exception>
    byte[] Unprotect(byte[] protectedData, TemplateBindingContracts binding);
}
