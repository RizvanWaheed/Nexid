namespace Nexid.Protocol.Saml.Application.Contracts;

public sealed record SsoOutcomeContracts(SsoOutcomeKindContracts Kind, SamlOutboundContracts? Outbound = null, Guid? ApplicationId = null, string? Error = null)
{
    public static SsoOutcomeContracts Fail(string error) => new(SsoOutcomeKindContracts.Error, Error: error);
}
