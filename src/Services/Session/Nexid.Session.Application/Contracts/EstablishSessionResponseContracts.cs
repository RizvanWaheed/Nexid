namespace Nexid.Session.Application.Contracts;

public sealed record EstablishSessionResponseContracts(string Status, string? PendingToken, IReadOnlyList<string>? Methods)
{
    public static EstablishSessionResponseContracts Ok() => new("ok", null, null);
    public static EstablishSessionResponseContracts MfaRequired(string pendingToken, IReadOnlyList<string> methods) => new("mfa_required", pendingToken, methods);
}
