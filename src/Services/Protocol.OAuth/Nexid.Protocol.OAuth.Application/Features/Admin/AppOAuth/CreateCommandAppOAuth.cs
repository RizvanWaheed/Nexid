using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/oauth</c>: Configure the OAuth/OIDC client.</summary>
public sealed record CreateCommandAppOAuth(Guid AppId, CreateOAuthClientInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
