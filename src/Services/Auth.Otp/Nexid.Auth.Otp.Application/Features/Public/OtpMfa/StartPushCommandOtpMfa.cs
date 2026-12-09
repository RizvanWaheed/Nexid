using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpMfa;

/// <summary>POST <c>/api/auth/otp/mfa/push/start</c>: Second factor: ask the registered phones for approval.</summary>
public sealed record StartPushCommandOtpMfa(PushStartRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
