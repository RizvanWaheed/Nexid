using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;

/// <summary>POST <c>/api/admin/kerberos/realms</c>: Add Kerberos realm.</summary>
public sealed record CreateCommandKerberosRealms(RealmInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
