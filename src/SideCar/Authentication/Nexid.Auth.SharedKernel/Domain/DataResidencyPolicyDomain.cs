using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>
/// Where an organisation's personal data is stored and processed. <see cref="Region"/> is set when the organisation is
/// created (the region of the installation that holds it) and is not changed through the API; moving an organisation is a
/// migration. With <see cref="RestrictTransfers"/>, personal data leaves the region only to the hosts listed.
/// </summary>
[WireName("DataResidencyPolicy")]
public sealed class DataResidencyPolicyDomain
{
    public string? Region { get; set; }
    /// <summary>Refuse outbound transfers (SIEM webhooks, SMS and push providers outside the region) unless allowed below.</summary>
    public bool RestrictTransfers { get; set; }
    /// <summary>Host names (or parent domains) personal data may be sent to, e.g. <c>siem.example.eu</c>.</summary>
    public List<string> AllowedTransferHosts { get; set; } = [];

    /// <summary>True when <paramref name="host"/> equals an allowed host or is a subdomain of one.</summary>
    public bool AllowsHost(string host)
    {
        if (!RestrictTransfers) return true;
        var h = host.Trim().TrimEnd('.').ToLowerInvariant();
        return AllowedTransferHosts.Select(a => a.Trim().TrimEnd('.').ToLowerInvariant()).Where(a => a.Length > 0)
            .Any(a => h == a || h.EndsWith("." + a, StringComparison.Ordinal));
    }
}
