using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>POST <c>/api/account/mfa/totp/enable</c>: Confirm and enable the authenticator app.</summary>
public sealed record EnableTotpCommandMfa(EnableTotpRequestContracts Req) : ICommandCqrs<EnableTotpResponseContracts>;
