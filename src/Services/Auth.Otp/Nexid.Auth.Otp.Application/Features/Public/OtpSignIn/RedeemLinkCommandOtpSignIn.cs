using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpSignIn;

/// <summary>POST <c>/api/auth/otp/link/redeem</c>: Passwordless: sign in with a magic link.</summary>
public sealed record RedeemLinkCommandOtpSignIn(LinkRedeemRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
