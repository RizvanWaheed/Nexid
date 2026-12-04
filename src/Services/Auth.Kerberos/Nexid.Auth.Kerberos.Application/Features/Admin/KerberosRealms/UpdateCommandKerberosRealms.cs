using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;

/// <summary>PUT <c>/api/admin/kerberos/realms/{id:guid}</c>: Update Kerberos realm.</summary>
public sealed record UpdateCommandKerberosRealms(Guid Id, RealmInputContracts Input) : ICommandCqrs<RealmViewContracts>;
