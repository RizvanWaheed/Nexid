using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>GET <c>/api/admin/ldap</c>: List LDAP connectors.</summary>
public sealed record ListQueryLdapConnectors : IQueryCqrs<List<LdapConnectorViewContracts>>;
