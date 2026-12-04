using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>POST <c>/internal/users/{id:guid}/email-confirmed</c>: Mark e-mail as confirmed.</summary>
public sealed record ConfirmEmailCommandUsers(Guid Id) : ICommandCqrs<OutcomeCqrs>;
