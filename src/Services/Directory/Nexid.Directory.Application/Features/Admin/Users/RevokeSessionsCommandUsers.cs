using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/revoke-sessions</c>: Revoke sessions.</summary>
public sealed record RevokeSessionsCommandUsers(Guid Id) : ICommandCqrs<OutcomeCqrs>;
