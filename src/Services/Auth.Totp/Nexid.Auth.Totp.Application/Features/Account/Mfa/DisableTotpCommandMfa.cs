using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>DELETE <c>/api/account/mfa/totp</c>: Remove the authenticator app.</summary>
public sealed record DisableTotpCommandMfa : ICommandCqrs<OutcomeCqrs>;
