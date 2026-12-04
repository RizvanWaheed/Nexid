using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>POST <c>/api/admin/groups</c>: Create group.</summary>
public sealed record CreateCommandGroups(GroupInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
