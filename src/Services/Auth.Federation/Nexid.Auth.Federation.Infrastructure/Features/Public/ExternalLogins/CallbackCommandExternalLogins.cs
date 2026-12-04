using Nexid.Auth.Federation.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Infrastructure.Features.Public.ExternalLogins;

/// <summary>
/// GET | POST <c>/api/auth/external/callback</c>: Identity provider callback. <see cref="State"/> is the challenge read from the
/// state cookie (null when missing or tampered); the other values are the provider's callback parameters. The result is
/// the URL to redirect the browser to.
/// </summary>
public sealed record CallbackCommandExternalLogins(ExternalChallengeStateServices? State, string? StateParameter, string? Code, string? AppleUser, string? Error)
    : ICommandCqrs<string>;
