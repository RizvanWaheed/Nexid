using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.AppRoles;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/roles</c>: Add role to app.</summary>
public sealed record CreateCommandAppRoles(Guid AppId, AppRoleInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
