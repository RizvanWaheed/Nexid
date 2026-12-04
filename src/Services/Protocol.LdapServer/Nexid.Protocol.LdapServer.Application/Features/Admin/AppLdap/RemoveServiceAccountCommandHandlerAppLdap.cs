using Nexid.Common.Cqrs;
using Nexid.Protocol.LdapServer.Application.Services;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>Handles <see cref="RemoveServiceAccountCommandAppLdap"/> (DELETE <c>/api/admin/apps/{appId:guid}/ldap/service-accounts/{accountId:guid}</c>: Delete service account).</summary>
public sealed class RemoveServiceAccountCommandHandlerAppLdap(LdapApplicationAdminService svc) : ICommandHandlerCqrs<RemoveServiceAccountCommandAppLdap, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RemoveServiceAccountCommandAppLdap command, CancellationToken ct)
    {
        var appId = command.AppId;
        var accountId = command.AccountId;
        await svc.DeleteServiceAccountAsync(appId, accountId, ct);
        return OutcomeCqrs.NoContent();
    }
}
