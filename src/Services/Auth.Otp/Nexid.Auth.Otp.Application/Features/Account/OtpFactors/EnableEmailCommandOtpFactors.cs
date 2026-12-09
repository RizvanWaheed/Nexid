using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>POST <c>/api/account/otp/email</c>: Turn on e-mail codes as a second factor.</summary>
public sealed record EnableEmailCommandOtpFactors : ICommandCqrs<OutcomeCqrs>;
