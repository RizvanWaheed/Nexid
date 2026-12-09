using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Security;

namespace Nexid.Bio.Tests.Security;

/// <summary>AES-256-GCM template protection: integrity, binding to tenant/subject/position, key rotation.</summary>
public sealed class TemplateProtectorTestsSecurity
{
    private static readonly TemplateBindingContracts Binding =
        new(Guid.NewGuid(), Guid.NewGuid(), BiometricModalityDomain.Fingerprint, BiometricPositionDomain.RightIndex, "sourceafis-3");

    private static AesGcmTemplateProtectorSecurity Create(string active, params string[] keyIds)
    {
        var options = new TemplateProtectionOptionsSecurity { ActiveKeyId = active };
        foreach (var id in keyIds) options.Keys[id] = Convert.ToBase64String(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id)));
        return new AesGcmTemplateProtectorSecurity(Microsoft.Extensions.Options.Options.Create(options));
    }

    [Fact]
    public void Roundtrip_restores_the_template()
    {
        var protector = Create("k1", "k1");
        var template = RandomNumberGenerator.GetBytes(512);
        var sealedTemplate = protector.Protect(template, Binding);
        Assert.Equal("k1", sealedTemplate.KeyId);
        Assert.Equal(template, protector.Unprotect(sealedTemplate.Data, Binding));
    }

    [Fact]
    public void Tampered_ciphertext_is_rejected()
    {
        var protector = Create("k1", "k1");
        var data = protector.Protect(RandomNumberGenerator.GetBytes(64), Binding).Data;
        data[^1] ^= 0x01;
        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(data, Binding));
    }

    [Fact]
    public void A_template_cannot_be_moved_to_another_tenant_subject_or_position()
    {
        var protector = Create("k1", "k1");
        var data = protector.Protect(RandomNumberGenerator.GetBytes(64), Binding).Data;
        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(data, Binding with { TenantId = Guid.NewGuid() }));
        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(data, Binding with { SubjectId = Guid.NewGuid() }));
        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(data, Binding with { Position = BiometricPositionDomain.LeftIndex }));
    }

    [Fact]
    public void A_retired_key_still_decrypts_after_rotation()
    {
        var template = RandomNumberGenerator.GetBytes(128);
        var data = Create("k1", "k1").Protect(template, Binding).Data;
        var after = Create("k2", "k1", "k2");
        Assert.Equal(template, after.Unprotect(data, Binding));
        Assert.Equal("k2", after.Protect(template, Binding).KeyId);
    }

    [Fact]
    public void An_unknown_key_is_rejected()
    {
        var data = Create("k1", "k1").Protect(RandomNumberGenerator.GetBytes(64), Binding).Data;
        Assert.ThrowsAny<CryptographicException>(() => Create("k2", "k2").Unprotect(data, Binding));
    }

    [Fact]
    public void An_invalid_key_configuration_fails_validation()
    {
        var options = new TemplateProtectionOptionsSecurity { ActiveKeyId = "k1" };
        options.Keys["k1"] = Convert.ToBase64String(new byte[16]);
        Assert.True(new TemplateProtectionOptionsValidatorSecurity().Validate(null, options).Failed);
    }
}
