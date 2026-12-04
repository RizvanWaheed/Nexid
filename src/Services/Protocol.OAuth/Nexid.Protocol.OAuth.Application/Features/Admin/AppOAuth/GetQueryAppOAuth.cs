using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/oauth</c>: Get OAuth/OIDC client settings.</summary>
public sealed record GetQueryAppOAuth(Guid AppId) : IQueryCqrs<OAuthSettingsViewContracts>;
