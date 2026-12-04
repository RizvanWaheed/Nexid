using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Internal.LdapConnectors;

/// <summary>GET <c>/internal/ldap/enabled</c>: Is an LDAP connector enabled.</summary>
public sealed record IsEnabledQueryLdapConnectors : IQueryCqrs<BoolDtoContracts>;
