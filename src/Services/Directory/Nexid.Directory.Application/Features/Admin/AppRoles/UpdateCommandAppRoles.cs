using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.AppRoles;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/roles/{roleId:guid}</c>: Update role.</summary>
public sealed record UpdateCommandAppRoles(Guid AppId, Guid RoleId, AppRoleInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
