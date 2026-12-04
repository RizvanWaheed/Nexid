using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Admin.UserPasswords;

/// <summary>POST <c>/api/admin/users/{userId:guid}/password/reset-email</c>: Send a password reset e-mail.</summary>
public sealed record SendResetEmailCommandUserPasswords(Guid UserId) : ICommandCqrs<OutcomeCqrs>;
