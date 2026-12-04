namespace Nexid.Audit.Application.Contracts;

/// <summary>The signing secret is shown once; it is stored encrypted with the service's Data Protection key ring.</summary>
public sealed record CreatedWebhookResponseContracts(Guid Id, string SigningSecret);
