namespace Nexid.Session.Application.Contracts;

public sealed record PendingStatusResponseContracts(IReadOnlyList<string> Methods, string DisplayName, string? Email);
