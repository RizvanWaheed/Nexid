using System.Collections.Frozen;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;

namespace Nexid.Bio.Security;

/// <summary>
/// AES-256-GCM template protection with key rotation. The associated data binds each ciphertext to its
/// subject, modality, position and algorithm, so a template cannot be swapped onto another identity
/// at the database level without detection.
/// Envelope: [version:1][keyIdLength:1][keyId][nonce:12][tag:16][ciphertext].
/// </summary>
internal sealed class AesGcmTemplateProtectorSecurity : ITemplateProtectorAbstractions
{
    private const byte FormatVersion = 1;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly FrozenDictionary<string, byte[]> _keys;

    public AesGcmTemplateProtectorSecurity(IOptions<TemplateProtectionOptionsSecurity> options)
    {
        var value = options.Value;
        var validation = new TemplateProtectionOptionsValidatorSecurity().Validate(null, value);
        if (validation.Failed)
        {
            throw new OptionsValidationException(nameof(TemplateProtectionOptionsSecurity), typeof(TemplateProtectionOptionsSecurity), validation.Failures ?? []);
        }

        _keys = value.Keys.ToFrozenDictionary(k => k.Key, k => Convert.FromBase64String(k.Value), StringComparer.Ordinal);
        ActiveKeyId = value.ActiveKeyId;
    }

    public string ActiveKeyId { get; }

    public ProtectedTemplateContracts Protect(ReadOnlySpan<byte> template, TemplateBindingContracts binding)
    {
        if (template.IsEmpty)
        {
            throw new ArgumentException("Template is empty.", nameof(template));
        }

        var keyIdBytes = Encoding.UTF8.GetBytes(ActiveKeyId);
        var headerLength = 2 + keyIdBytes.Length;
        var output = new byte[headerLength + NonceSize + TagSize + template.Length];
        output[0] = FormatVersion;
        output[1] = (byte)keyIdBytes.Length;
        keyIdBytes.CopyTo(output, 2);

        var nonce = output.AsSpan(headerLength, NonceSize);
        var tag = output.AsSpan(headerLength + NonceSize, TagSize);
        var cipher = output.AsSpan(headerLength + NonceSize + TagSize);
        RandomNumberGenerator.Fill(nonce);

        var associatedData = BuildAssociatedData(binding, output.AsSpan(0, headerLength));
        using var aes = new AesGcm(_keys[ActiveKeyId], TagSize);
        aes.Encrypt(nonce, template, cipher, tag, associatedData);

        return new ProtectedTemplateContracts(output, ActiveKeyId);
    }

    public byte[] Unprotect(byte[] protectedData, TemplateBindingContracts binding)
    {
        ArgumentNullException.ThrowIfNull(protectedData);
        if (protectedData.Length < 2)
        {
            throw new TemplateProtectionExceptionSecurity("Protected template is truncated.");
        }

        if (protectedData[0] != FormatVersion)
        {
            throw new TemplateProtectionExceptionSecurity($"Unsupported template envelope version {protectedData[0]}.");
        }

        var headerLength = 2 + protectedData[1];
        if (protectedData.Length <= headerLength + NonceSize + TagSize)
        {
            throw new TemplateProtectionExceptionSecurity("Protected template is truncated.");
        }

        var keyId = Encoding.UTF8.GetString(protectedData, 2, protectedData[1]);
        if (!_keys.TryGetValue(keyId, out var key))
        {
            throw new TemplateProtectionExceptionSecurity($"Template protection key '{keyId}' is not configured.");
        }

        var data = protectedData.AsSpan();
        var nonce = data.Slice(headerLength, NonceSize);
        var tag = data.Slice(headerLength + NonceSize, TagSize);
        var cipher = data[(headerLength + NonceSize + TagSize)..];
        var plaintext = new byte[cipher.Length];
        var associatedData = BuildAssociatedData(binding, data[..headerLength]);

        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, cipher, tag, plaintext, associatedData);
            return plaintext;
        }
        catch (AuthenticationTagMismatchException ex)
        {
            CryptographicOperations.ZeroMemory(plaintext);
            throw new TemplateProtectionExceptionSecurity("Template integrity check failed (tampered data or mismatched binding).", ex);
        }
    }

    private static byte[] BuildAssociatedData(TemplateBindingContracts binding, ReadOnlySpan<byte> header)
    {
        var context = Encoding.UTF8.GetBytes(
            $"nexid-biometrics|v2|{binding.TenantId:N}|{binding.SubjectId:N}|{(int)binding.Modality}|{(int)binding.Position}|{binding.Algorithm}|");
        var result = new byte[context.Length + header.Length];
        context.CopyTo(result, 0);
        header.CopyTo(result.AsSpan(context.Length));
        return result;
    }
}
