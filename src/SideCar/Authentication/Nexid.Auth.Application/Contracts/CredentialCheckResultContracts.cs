namespace Nexid.Auth.Contracts;

/// <param name="Outcome">ok | invalid | locked | inactive</param>
public sealed record CredentialCheckResultContracts(string Outcome, Guid? UserId, IReadOnlyList<string> Amr)
{
    public bool Ok => Outcome == "ok" && UserId is not null;
}
