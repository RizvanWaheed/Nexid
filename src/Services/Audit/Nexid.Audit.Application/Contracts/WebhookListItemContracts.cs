using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Contracts;

public sealed record WebhookListItemContracts(Guid Id, string Name, string Url, WebhookFormatDomain Format, IReadOnlyList<string> EventPrefixes, bool Enabled, DateTimeOffset CreatedAt,
    int Pending, int Failed, DateTimeOffset? LastDelivered);
