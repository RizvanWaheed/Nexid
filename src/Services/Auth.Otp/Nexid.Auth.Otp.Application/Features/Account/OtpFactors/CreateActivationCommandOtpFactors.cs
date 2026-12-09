using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>POST <c>/api/account/otp/push/activations</c>: Create a code (QR) to register a phone for push approval.</summary>
public sealed record CreateActivationCommandOtpFactors : ICommandCqrs<OutcomeCqrs>;
