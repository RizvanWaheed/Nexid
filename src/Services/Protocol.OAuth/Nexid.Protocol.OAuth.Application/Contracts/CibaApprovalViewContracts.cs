namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>A request waiting for the signed-in user's answer (My Account › Agent approvals).</summary>
public sealed record CibaApprovalViewContracts(Guid Id, string ClientName, string? LogoUrl, string? BindingMessage, IReadOnlyList<string> Scopes,
    string? ResourceName, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);
