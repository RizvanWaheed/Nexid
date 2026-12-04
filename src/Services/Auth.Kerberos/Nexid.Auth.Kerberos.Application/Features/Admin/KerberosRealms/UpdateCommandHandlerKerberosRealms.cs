using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;

/// <summary>Handles <see cref="UpdateCommandKerberosRealms"/> (PUT <c>/api/admin/kerberos/realms/{id:guid}</c>: Update Kerberos realm).</summary>
public sealed class UpdateCommandHandlerKerberosRealms(RealmAdminService svc) : ICommandHandlerCqrs<UpdateCommandKerberosRealms, RealmViewContracts>
{
    public Task<RealmViewContracts> HandleAsync(UpdateCommandKerberosRealms command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        return svc.UpdateAsync(id, input, ct);
    }
}
