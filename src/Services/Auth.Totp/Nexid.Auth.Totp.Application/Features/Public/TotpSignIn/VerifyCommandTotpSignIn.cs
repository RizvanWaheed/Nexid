using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Public.TotpSignIn;

/// <summary>POST <c>/api/auth/totp/verify</c>: Verify authenticator code.</summary>
public sealed record VerifyCommandTotpSignIn(VerifyCodeRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
