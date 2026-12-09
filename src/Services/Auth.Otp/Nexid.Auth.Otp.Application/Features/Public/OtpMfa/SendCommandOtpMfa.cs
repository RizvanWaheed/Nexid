using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpMfa;

/// <summary>POST <c>/api/auth/otp/mfa/send</c>: Second factor: send an e-mail or SMS code.</summary>
public sealed record SendCommandOtpMfa(MfaSendRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
