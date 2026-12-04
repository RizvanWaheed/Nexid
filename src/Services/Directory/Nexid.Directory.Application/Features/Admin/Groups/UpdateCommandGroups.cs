using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>PUT <c>/api/admin/groups/{id:guid}</c>: Update group.</summary>
public sealed record UpdateCommandGroups(Guid Id, GroupInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
