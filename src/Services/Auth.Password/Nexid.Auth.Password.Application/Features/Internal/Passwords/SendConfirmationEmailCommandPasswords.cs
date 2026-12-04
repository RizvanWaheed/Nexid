using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>POST <c>/internal/passwords/{userId:guid}/confirmation-email</c>: Send confirmation e-mail.</summary>
public sealed record SendConfirmationEmailCommandPasswords(Guid UserId) : ICommandCqrs<OutcomeCqrs>;
