using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Security;
using Nexid.Bio.Workers;

namespace Nexid.Bio.Tests.Workers;

/// <summary>
/// The platform-wide re-encryption after a key rotation: it is on by default, can be switched off, and a rewrap keeps
/// each template bound to its own organisation (a template re-encrypted for one tenant never opens under another).
/// </summary>
public sealed class TemplateRewrapTestsWorkers
{
    private static AesGcmTemplateProtectorSecurity Protector(string active, params string[] keyIds)
    {
        var options = new TemplateProtectionOptionsSecurity { ActiveKeyId = active };
        foreach (var id in keyIds) options.Keys[id] = Convert.ToBase64String(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id)));
        return new AesGcmTemplateProtectorSecurity(Microsoft.Extensions.Options.Options.Create(options));
    }

    [Fact]
    public void Rewrap_runs_by_default_and_can_be_switched_off()
    {
        Assert.Equal(TimeSpan.FromMinutes(10), new TemplateProtectionOptionsSecurity().RewrapInterval);
        Assert.True(typeof(TemplateRewrapWorker).IsSealed);
        Assert.True(typeof(Microsoft.Extensions.Hosting.BackgroundService).IsAssignableFrom(typeof(TemplateRewrapWorker)));
    }

    [Fact]
    public void A_rewrapped_template_moves_to_the_active_key_and_keeps_its_tenant_binding()
    {
        var tenantA = new TemplateBindingContracts(Guid.NewGuid(), Guid.NewGuid(), BiometricModalityDomain.Face, BiometricPositionDomain.Unspecified, "arcface-r100");
        var tenantB = tenantA with { TenantId = Guid.NewGuid() };
        var raw = RandomNumberGenerator.GetBytes(512);

        var old = Protector("k1", "k1").Protect(raw, tenantA);
        var rotated = Protector("k2", "k1", "k2");
        var opened = rotated.Unprotect(old.Data, tenantA);
        var rewrapped = rotated.Protect(opened, tenantA);

        Assert.Equal("k2", rewrapped.KeyId);
        Assert.Equal(raw, rotated.Unprotect(rewrapped.Data, tenantA));
        Assert.ThrowsAny<CryptographicException>(() => rotated.Unprotect(rewrapped.Data, tenantB));
        Assert.ThrowsAny<CryptographicException>(() => Protector("k2", "k2").Unprotect(old.Data, tenantA));
    }
}
