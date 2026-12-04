using Nexid.Common.Cqrs;
using Nexid.Protocol.LdapServer.Application.Contracts;

namespace Nexid.Protocol.LdapServer.Application.Features.Admin.AppLdap;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/ldap/service-accounts/{accountId:guid}/rotate</c>: Rotate service account.</summary>
public sealed record RotateServiceAccountCommandAppLdap(Guid AppId, Guid AccountId) : ICommandCqrs<ServiceAccountCreatedContracts>;
