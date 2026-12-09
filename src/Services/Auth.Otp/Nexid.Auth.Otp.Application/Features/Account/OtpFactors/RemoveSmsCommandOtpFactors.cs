using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>DELETE <c>/api/account/otp/sms</c>: Remove the phone number.</summary>
public sealed record RemoveSmsCommandOtpFactors : ICommandCqrs<OutcomeCqrs>;
