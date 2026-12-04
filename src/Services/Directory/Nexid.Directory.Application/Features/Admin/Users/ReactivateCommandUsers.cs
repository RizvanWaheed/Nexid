using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/reactivate</c>: Reactivate user.</summary>
public sealed record ReactivateCommandUsers(Guid Id) : ICommandCqrs<OutcomeCqrs>;
