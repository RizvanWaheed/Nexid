using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapOperationResultContracts(LdapResultCode Code, string MatchedDn = "", string Message = "")
{
    public static readonly LdapOperationResultContracts Success = new(LdapResultCode.Success);
    public static LdapOperationResultContracts Error(LdapResultCode code, string message) => new(code, "", message);
}
