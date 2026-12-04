using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Admin.Groups;

/// <summary>DELETE <c>/api/admin/groups/{id:guid}</c>: Delete group.</summary>
public sealed record DeleteCommandGroups(Guid Id) : ICommandCqrs<OutcomeCqrs>;
