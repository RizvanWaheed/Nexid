using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpSignIn;

/// <summary>POST <c>/api/auth/otp/email/verify</c>: Passwordless: sign in with the e-mailed code.</summary>
public sealed record VerifyEmailCommandOtpSignIn(EmailVerifyRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
