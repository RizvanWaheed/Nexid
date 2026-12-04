using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/oauth/secret</c>: Regenerate the client secret.</summary>
public sealed record RegenerateSecretCommandAppOAuth(Guid AppId) : ICommandCqrs<SecretResponseContracts>;
