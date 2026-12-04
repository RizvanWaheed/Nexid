using Nexid.Common.Cqrs;
using Nexid.Protocol.LdapServer.Application.Contracts;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/ldap/service-accounts</c>: Create service account.</summary>
public sealed record AddServiceAccountCommandAppLdap(Guid AppId, ServiceAccountInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
