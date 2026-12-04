using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/oauth</c>: Update OAuth of app.</summary>
public sealed record UpdateCommandAppOAuth(Guid AppId, OAuthSettingsInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
