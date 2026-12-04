using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Admin.AppRoles;

/// <summary>DELETE <c>/api/admin/apps/{appId:guid}/roles/{roleId:guid}</c>: Remove role from app.</summary>
public sealed record DeleteCommandAppRoles(Guid AppId, Guid RoleId) : ICommandCqrs<OutcomeCqrs>;
