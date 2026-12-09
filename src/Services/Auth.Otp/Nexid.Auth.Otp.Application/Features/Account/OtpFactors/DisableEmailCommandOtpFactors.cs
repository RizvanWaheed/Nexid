using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>DELETE <c>/api/account/otp/email</c>: Turn off e-mail codes.</summary>
public sealed record DisableEmailCommandOtpFactors : ICommandCqrs<OutcomeCqrs>;
