using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>DELETE <c>/api/admin/groups/{id:guid}/members/{userId:guid}</c>: Remove member from group.</summary>
public sealed record RemoveMemberCommandGroups(Guid Id, Guid UserId) : ICommandCqrs<OutcomeCqrs>;
