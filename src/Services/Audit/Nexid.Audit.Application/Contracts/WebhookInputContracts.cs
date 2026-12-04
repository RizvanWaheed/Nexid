using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Contracts;

public sealed record WebhookInputContracts(string Name, string Url, WebhookFormatDomain Format, List<string> EventPrefixes, bool Enabled);
