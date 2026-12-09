using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpSignIn;

/// <summary>POST <c>/api/auth/otp/email/start</c>: Passwordless: e-mail a sign-in link or code.</summary>
public sealed record StartEmailCommandOtpSignIn(EmailStartRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
