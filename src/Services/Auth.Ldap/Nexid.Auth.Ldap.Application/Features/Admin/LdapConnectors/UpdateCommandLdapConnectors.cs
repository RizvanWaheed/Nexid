using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>PUT <c>/api/admin/ldap/{id:guid}</c>: Update LDAP connector.</summary>
public sealed record UpdateCommandLdapConnectors(Guid Id, LdapConnectorInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
