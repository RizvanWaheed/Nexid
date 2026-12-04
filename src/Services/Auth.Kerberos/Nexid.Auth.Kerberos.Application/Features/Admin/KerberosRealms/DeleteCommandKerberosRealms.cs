using System.Text.Encodings.Web;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Admin.KerberosRealms;

/// <summary>DELETE <c>/api/admin/kerberos/realms/{id:guid}</c>: Delete Kerberos realm.</summary>
public sealed record DeleteCommandKerberosRealms(Guid Id) : ICommandCqrs<OutcomeCqrs>;
