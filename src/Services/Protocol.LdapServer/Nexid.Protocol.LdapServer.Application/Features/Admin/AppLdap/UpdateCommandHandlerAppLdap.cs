using Nexid.Common.Cqrs;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Application.Services;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>Handles <see cref="UpdateCommandAppLdap"/> (PUT <c>/api/admin/apps/{appId:guid}/ldap</c>: Update LDAP of app).</summary>
public sealed class UpdateCommandHandlerAppLdap(LdapApplicationAdminService svc) : ICommandHandlerCqrs<UpdateCommandAppLdap, LdapApplicationViewContracts>
{
    public Task<LdapApplicationViewContracts> HandleAsync(UpdateCommandAppLdap command, CancellationToken ct)
    {
        var appId = command.AppId;
        var input = command.Input;
        return svc.SaveAsync(appId, input, ct);
    }
}
