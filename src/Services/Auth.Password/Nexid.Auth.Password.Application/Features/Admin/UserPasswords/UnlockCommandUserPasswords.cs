using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Admin.UserPasswords;

/// <summary>POST <c>/api/admin/users/{userId:guid}/password/unlock</c>: Unlock a locked-out account.</summary>
public sealed record UnlockCommandUserPasswords(Guid UserId) : ICommandCqrs<OutcomeCqrs>;
