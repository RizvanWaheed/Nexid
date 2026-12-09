using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>POST <c>/api/account/otp/sms</c>: Add a phone number for SMS codes (sends a confirmation code).</summary>
public sealed record StartSmsCommandOtpFactors(SmsStartRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
