namespace Nexid.Protocol.WsFederation.Application.Contracts;

/// <summary><see cref="Fields"/> are posted to <see cref="ReplyUrl"/> (wa, wresult, wctx).</summary>
public sealed record WsFedOutcomeContracts(WsFedOutcomeKindContracts Kind, string? ReplyUrl = null, IReadOnlyDictionary<string, string>? Fields = null, Guid? ApplicationId = null,
    string? Error = null)
{
    public static WsFedOutcomeContracts Fail(string error) => new(WsFedOutcomeKindContracts.Error, Error: error);
}
