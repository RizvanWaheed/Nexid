using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>POST <c>/api/admin/ldap</c>: Create LDAP connector.</summary>
public sealed record CreateCommandLdapConnectors(LdapConnectorInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
