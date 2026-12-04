using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>DELETE <c>/api/admin/ldap/{id:guid}</c>: Delete LDAP connector.</summary>
public sealed record DeleteCommandLdapConnectors(Guid Id) : ICommandCqrs<OutcomeCqrs>;
