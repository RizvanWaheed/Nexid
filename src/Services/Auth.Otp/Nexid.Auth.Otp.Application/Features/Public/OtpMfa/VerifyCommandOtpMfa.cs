using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpMfa;

/// <summary>POST <c>/api/auth/otp/mfa/verify</c>: Second factor: verify an e-mail or SMS code.</summary>
public sealed record VerifyCommandOtpMfa(MfaVerifyRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
