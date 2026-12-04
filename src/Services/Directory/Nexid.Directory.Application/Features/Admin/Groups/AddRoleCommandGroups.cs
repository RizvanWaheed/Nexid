using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>POST <c>/api/admin/groups/{id:guid}/roles</c>: Add role to group.</summary>
public sealed record AddRoleCommandGroups(Guid Id, GroupRoleInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
