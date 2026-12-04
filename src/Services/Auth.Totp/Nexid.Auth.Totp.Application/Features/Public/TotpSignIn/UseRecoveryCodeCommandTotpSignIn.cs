using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Public.TotpSignIn;

/// <summary>POST <c>/api/auth/totp/recovery</c>: Use a recovery code.</summary>
public sealed record UseRecoveryCodeCommandTotpSignIn(VerifyCodeRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
