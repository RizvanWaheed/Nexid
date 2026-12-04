using Nexid.Auth.Federation.Application.Services;

namespace Nexid.Auth.Federation.Infrastructure.Features.Public.ExternalLogins;

/// <summary>Where to send the browser; <see cref="State"/> is set when a challenge was built and must be stored in the state cookie.</summary>
public sealed record ExternalLoginStartExternalLogins(string RedirectUrl, ExternalChallengeStateServices? State);
