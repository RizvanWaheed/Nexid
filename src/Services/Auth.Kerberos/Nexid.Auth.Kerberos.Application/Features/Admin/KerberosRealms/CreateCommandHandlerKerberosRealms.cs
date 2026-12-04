using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;

/// <summary>Handles <see cref="CreateCommandKerberosRealms"/> (POST <c>/api/admin/kerberos/realms</c>: Add Kerberos realm).</summary>
public sealed class CreateCommandHandlerKerberosRealms(RealmAdminService svc) : ICommandHandlerCqrs<CreateCommandKerberosRealms, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandKerberosRealms command, CancellationToken ct)
    {
        var input = command.Input;
        var created = await svc.CreateAsync(input, ct);
        return OutcomeCqrs.Created($"/api/admin/kerberos/realms/{created.Id}", created);
    }
}
