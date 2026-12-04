using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;

/// <summary>Handles <see cref="DeleteCommandKerberosRealms"/> (DELETE <c>/api/admin/kerberos/realms/{id:guid}</c>: Delete Kerberos realm).</summary>
public sealed class DeleteCommandHandlerKerberosRealms(RealmAdminService svc) : ICommandHandlerCqrs<DeleteCommandKerberosRealms, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandKerberosRealms command, CancellationToken ct)
    {
        var id = command.Id;
        await svc.DeleteAsync(id, ct);
        return OutcomeCqrs.NoContent();
    }
}
