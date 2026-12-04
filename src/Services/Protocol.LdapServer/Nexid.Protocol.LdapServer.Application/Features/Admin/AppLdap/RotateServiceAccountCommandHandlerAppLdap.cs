using Nexid.Common.Cqrs;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Application.Services;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>Handles <see cref="RotateServiceAccountCommandAppLdap"/> (POST <c>/api/admin/apps/{appId:guid}/ldap/service-accounts/{accountId:guid}/rotate</c>: Rotate service account).</summary>
public sealed class RotateServiceAccountCommandHandlerAppLdap(LdapApplicationAdminService svc) : ICommandHandlerCqrs<RotateServiceAccountCommandAppLdap, ServiceAccountCreatedContracts>
{
    public Task<ServiceAccountCreatedContracts> HandleAsync(RotateServiceAccountCommandAppLdap command, CancellationToken ct)
    {
        var appId = command.AppId;
        var accountId = command.AccountId;
        return svc.RotateSecretAsync(appId, accountId, ct);
    }
}
