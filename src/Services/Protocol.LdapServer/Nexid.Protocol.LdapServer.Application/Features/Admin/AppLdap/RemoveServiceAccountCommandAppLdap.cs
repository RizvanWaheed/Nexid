using Nexid.Common.Cqrs;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>DELETE <c>/api/admin/apps/{appId:guid}/ldap/service-accounts/{accountId:guid}</c>: Delete service account.</summary>
public sealed record RemoveServiceAccountCommandAppLdap(Guid AppId, Guid AccountId) : ICommandCqrs<OutcomeCqrs>;
