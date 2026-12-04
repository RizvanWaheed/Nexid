using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;

/// <summary>GET <c>/api/admin/kerberos/realms</c>: List Kerberos realms.</summary>
public sealed record ListQueryKerberosRealms : IQueryCqrs<IReadOnlyList<RealmViewContracts>>;
