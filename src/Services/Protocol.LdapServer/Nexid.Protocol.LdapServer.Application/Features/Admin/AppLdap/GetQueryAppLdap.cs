using Nexid.Common.Cqrs;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/ldap</c>: Get LDAP settings.</summary>
public sealed record GetQueryAppLdap(Guid AppId) : IQueryCqrs<OutcomeCqrs>;
