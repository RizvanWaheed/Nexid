using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>POST <c>/api/account/otp/sms/confirm</c>: Confirm the phone number with the code it received.</summary>
public sealed record ConfirmSmsCommandOtpFactors(SmsConfirmRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
