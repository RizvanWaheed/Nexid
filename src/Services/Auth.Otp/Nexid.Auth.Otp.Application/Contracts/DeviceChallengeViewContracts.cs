namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Choices">Three numbers to pick from (number matching), or null: approve or deny only.</param>
/// <param name="Kind"><c>signin</c> (a second factor) or <c>ciba</c> (an application asks for the user's approval).</param>
/// <param name="Client">CIBA: the application asking.</param>
/// <param name="BindingMessage">CIBA: the text the application also shows, to compare.</param>
/// <param name="Scopes">CIBA: what the application asks for (API name first when one is named).</param>
public sealed record DeviceChallengeViewContracts(Guid Id, IReadOnlyList<int>? Choices, string? IpAddress, string? UserAgent, string Organisation,
    DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, string Kind = "signin", string? Client = null, string? BindingMessage = null,
    IReadOnlyList<string>? Scopes = null);
