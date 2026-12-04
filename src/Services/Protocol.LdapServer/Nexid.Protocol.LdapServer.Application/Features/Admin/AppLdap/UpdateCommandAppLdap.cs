using Nexid.Common.Cqrs;
using Nexid.Protocol.LdapServer.Application.Contracts;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/ldap</c>: Update LDAP of app.</summary>
public sealed record UpdateCommandAppLdap(Guid AppId, LdapApplicationInputContracts Input) : ICommandCqrs<LdapApplicationViewContracts>;
