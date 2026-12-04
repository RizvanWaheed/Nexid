using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>POST <c>/api/admin/groups/{id:guid}/members</c>: Add member to group.</summary>
public sealed record AddMemberCommandGroups(Guid Id, MembersInputContracts Input) : ICommandCqrs<AddedCountResponseContracts>;
