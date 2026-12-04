using System.Net;
using System.Text.RegularExpressions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Radius.Domain;

/// <summary>A NAS (VPN concentrator, Wi-Fi controller, firewall…) allowed to send Access-Requests from <see cref="Address"/>.</summary>
public sealed partial class RadiusClient : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ApplicationId { get; set; }
    public required string Name { get; set; }
    /// <summary>Source IP address or CIDR range of the NAS.</summary>
    public required string Address { get; set; }
    public required string ProtectedSecret { get; set; }
    /// <summary>Require Message-Authenticator on every Access-Request (BlastRADIUS, CVE-2024-3596). Disable only for legacy NAS.</summary>
    public bool RequireMessageAuthenticator { get; set; } = true;
    public RadiusMfaMode MfaMode { get; set; } = RadiusMfaMode.Challenge;
    /// <summary>Return the user's application roles as Filter-Id attributes (VPN group policies, VLAN profiles).</summary>
    public bool SendRolesAsFilterId { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }

    public IPNetwork Network => ParseNetwork(Address) ?? throw new DomainValidationExceptionDomain($"Invalid address '{Address}'.");

    public static IPNetwork? ParseNetwork(string address)
    {
        var a = address.Trim();
        if (IPNetwork.TryParse(a, out var network)) return network;
        return IPAddress.TryParse(a, out var ip) ? new IPNetwork(ip, ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128) : null;
    }

    public void Validate(string? newSecret)
    {
        if (!NamePattern().IsMatch(Name)) throw new DomainValidationExceptionDomain("Name must be 1–64 letters, digits, '.', '_' or '-'.");
        var network = ParseNetwork(Address) ?? throw new DomainValidationExceptionDomain("Enter an IP address or CIDR range.");
        if (network.PrefixLength < (network.BaseAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 16 : 48))
            throw new DomainValidationExceptionDomain("The address range is too broad (at most /16 for IPv4, /48 for IPv6).");
        Address = network.ToString();
        if (newSecret is not null && (newSecret.Length < 16 || newSecret.Length > 128))
            throw new DomainValidationExceptionDomain("The shared secret must be 16–128 characters.");
    }

    [GeneratedRegex("^[A-Za-z0-9._-]{1,64}$")]
    private static partial Regex NamePattern();
}
