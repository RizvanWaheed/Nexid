using Nexid.Common.Cqrs;
using Nexid.Protocol.LdapServer.Application.Services;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>Handles <see cref="AddServiceAccountCommandAppLdap"/> (POST <c>/api/admin/apps/{appId:guid}/ldap/service-accounts</c>: Create service account).</summary>
public sealed class AddServiceAccountCommandHandlerAppLdap(LdapApplicationAdminService svc) : ICommandHandlerCqrs<AddServiceAccountCommandAppLdap, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(AddServiceAccountCommandAppLdap command, CancellationToken ct)
    {
        var appId = command.AppId;
        var input = command.Input;
        return OutcomeCqrs.Created($"/api/admin/apps/{appId}/ldap", await svc.CreateServiceAccountAsync(appId, input, ct));
    }
}
