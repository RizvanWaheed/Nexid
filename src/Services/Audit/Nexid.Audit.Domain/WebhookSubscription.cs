using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Audit.Domain;

public sealed class WebhookSubscription : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public required string Url { get; set; }
    public required string SecretProtected { get; set; }
    public WebhookFormatDomain Format { get; set; } = WebhookFormatDomain.Json;
    /// <summary>Event-type prefixes to forward (e.g. "user.login", "admin."). Empty = everything.</summary>
    public List<string> EventPrefixes { get; set; } = [];
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool Matches(string eventType) =>
        EventPrefixes.Count == 0 || EventPrefixes.Any(p => eventType.StartsWith(p, StringComparison.Ordinal));
}
