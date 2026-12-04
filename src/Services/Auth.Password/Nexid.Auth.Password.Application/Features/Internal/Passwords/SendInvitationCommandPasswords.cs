using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>POST <c>/internal/passwords/{userId:guid}/invitation</c>: Send invitation e-mail.</summary>
public sealed record SendInvitationCommandPasswords(Guid UserId) : ICommandCqrs<OutcomeCqrs>;
