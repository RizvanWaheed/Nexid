namespace Nexid.Protocol.LdapServer.Infrastructure.Hosting;

public sealed class LdapServerOptionsHosting
{
    public const string Section = "Nexid:LdapServer";

    /// <summary>Plain LDAP (StartTLS-capable) port inside the container; null disables it.</summary>
    public int? Port { get; set; } = 3389;
    /// <summary>LDAPS port inside the container; requires a certificate.</summary>
    public int? TlsPort { get; set; } = 3636;
    /// <summary>Published host name and ports shown to administrators (what clients connect to through NGINX/Swarm).</summary>
    public string PublicHost { get; set; } = "localhost";
    public int? PublicPort { get; set; } = 389;
    public int? PublicTlsPort { get; set; } = 636;
    public string? CertificatePath { get; set; }
    public string? CertificatePassword { get; set; }
    public bool RequireSecureBind { get; set; } = true;
    public string Suffix { get; set; } = "dc=nexid";
    public int MaxConnections { get; set; } = 2000;
    public int IdleTimeoutSeconds { get; set; } = 300;
    public int MaxMessageBytes { get; set; } = 256 * 1024;
    public int MaxSizeLimit { get; set; } = 5000;
    public int CacheSeconds { get; set; } = 60;
    public int MaxFailedBinds { get; set; } = 5;
}
