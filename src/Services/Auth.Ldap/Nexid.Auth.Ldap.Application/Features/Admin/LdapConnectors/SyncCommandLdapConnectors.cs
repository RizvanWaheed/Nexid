using Nexid.Common.Cqrs;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>POST <c>/api/admin/ldap/{id:guid}/sync</c>: Synchronise now.</summary>
public sealed record SyncCommandLdapConnectors(Guid Id) : ICommandCqrs<OutcomeCqrs>;
