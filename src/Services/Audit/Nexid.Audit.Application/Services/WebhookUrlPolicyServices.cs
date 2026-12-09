using System.Net;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Application.Services;

/// <summary>SSRF guard for SIEM endpoints: HTTPS only, no loopback/link-local/private literals or cluster-internal names.</summary>
public static class WebhookUrlPolicyServices
{
    public static void Validate(string? url, NexidOptions options)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) throw new DomainValidationExceptionDomain("Enter an absolute URL.");
        if (uri.Scheme != Uri.UriSchemeHttps && !(options.AllowInsecureWebhooks && uri.Scheme == Uri.UriSchemeHttp))
            throw new DomainValidationExceptionDomain("Webhook endpoints must use HTTPS.");
        if (options.AllowInsecureWebhooks) return;

        var host = uri.IdnHost;
        if (uri.IsLoopback || host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
            || !host.Contains('.') || (IPAddress.TryParse(host, out var ip) && IsPrivate(ip)))
            throw new DomainValidationExceptionDomain("Internal addresses are not allowed for webhooks.");
    }

    /// <summary>Data residency: an organisation that restricts transfers sends audit events only to the hosts it allows.</summary>
    public static void ValidateTransfer(string? url, DataResidencyPolicyDomain residency)
    {
        if (!residency.RestrictTransfers || !Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        if (!residency.AllowsHost(uri.IdnHost))
            throw new TransferRestrictedExceptionDomain($"{uri.IdnHost} is not among the hosts this organisation allows personal data to be sent to (Settings → Privacy).");
    }

    public static bool IsPrivate(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal) return true;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        var b = ip.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168)
                                 || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] is >= 64 and <= 127) || b[0] == 0);
    }
}
