using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace Nexid.Common.Caching.Memcached;

/// <summary>TLS settings of Memcached connections: server name, and an optional private CA the chain must end in.</summary>
public sealed class MemcachedTlsMemcached(string? serverName, X509Certificate2? caCertificate)
{
    public string? ServerName { get; } = serverName;

    public bool Validate(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors)
    {
        if (errors == SslPolicyErrors.None) return true;
        if (caCertificate is null || certificate is null || (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) != 0) return false;
        using var custom = new X509Chain();
        custom.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        custom.ChainPolicy.CustomTrustStore.Add(caCertificate);
        custom.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return custom.Build(certificate as X509Certificate2 ?? new X509Certificate2(certificate));
    }
}
