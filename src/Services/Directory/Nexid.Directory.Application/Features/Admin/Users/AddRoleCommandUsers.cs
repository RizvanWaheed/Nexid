using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/roles</c>: Assign a role to user.</summary>
public sealed record AddRoleCommandUsers(Guid Id, AssignRoleRequestContracts Input) : ICommandCqrs<OutcomeCqrs>;
