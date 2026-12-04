using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;

/// <summary>Handles <see cref="ListQueryKerberosRealms"/> (GET <c>/api/admin/kerberos/realms</c>: List Kerberos realms).</summary>
public sealed class ListQueryHandlerKerberosRealms(RealmAdminService svc) : IQueryHandlerCqrs<ListQueryKerberosRealms, IReadOnlyList<RealmViewContracts>>
{
    public Task<IReadOnlyList<RealmViewContracts>> HandleAsync(ListQueryKerberosRealms query, CancellationToken ct)
    {
        return svc.ListAsync(ct);
    }
}
