using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>GET <c>/api/account/mfa/totp</c>: Get authenticator app status.</summary>
public sealed record GetTotpStatusQueryMfa : IQueryCqrs<TotpStatusResponseContracts>;
