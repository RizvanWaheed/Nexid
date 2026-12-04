using System.Text;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Protocol.LdapServer.Application.Services;

/// <summary>Extended operations other than StartTLS (which the transport handles): "Who am I?" (RFC 4532).</summary>
public sealed class LdapExtendedHandlerServices
{
    public LdapExtendedResponseContracts Handle(LdapConnectionStateContracts state, LdapExtendedRequestContracts request) =>
        request.Oid == LdapExtendedRequestContracts.WhoAmI
            ? new LdapExtendedResponseContracts(LdapOperationResultContracts.Success, null,
                Encoding.UTF8.GetBytes(state.BoundDn is null ? "" : "dn:" + state.BoundDn))
            : new LdapExtendedResponseContracts(LdapOperationResultContracts.Error(LdapResultCode.ProtocolError, $"Unsupported extended operation {request.Oid}."), null, null);
}
