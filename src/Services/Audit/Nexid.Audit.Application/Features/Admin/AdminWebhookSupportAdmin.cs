using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Contracts;
using Nexid.Audit.Application.Services;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin;

/// <summary>SIEM webhooks (Enterprise plan): subscriptions, secrets, test events and delivery log.</summary>
public static class AdminWebhookSupportAdmin
{
    public static void Validate(WebhookInputContracts input, NexidOptions options)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 128) throw new DomainValidationExceptionDomain("Name is required (max 128).");
        WebhookUrlPolicyServices.Validate(input.Url, options);
    }

    public static List<string> Normalize(IEnumerable<string>? prefixes) =>
        (prefixes ?? []).Select(p => p.Trim()).Where(p => p.Length > 0).Distinct(StringComparer.Ordinal).ToList();
}
