using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpMfa;

/// <summary>POST <c>/api/auth/otp/mfa/push/status</c>: Second factor: poll a push approval.</summary>
public sealed record PushStatusCommandOtpMfa(PushStatusRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
