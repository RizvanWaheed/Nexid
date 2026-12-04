using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>POST <c>/api/admin/ldap/{id:guid}/test</c>: Test the connection.</summary>
public sealed record TestCommandLdapConnectors(Guid Id) : ICommandCqrs<LdapTestResultContracts>;
