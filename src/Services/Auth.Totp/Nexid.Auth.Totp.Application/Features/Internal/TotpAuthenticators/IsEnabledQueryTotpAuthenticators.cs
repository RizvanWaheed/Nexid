using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Internal.TotpAuthenticators;

/// <summary>GET <c>/internal/totp/{userId:guid}/enabled</c>: Is the authenticator app enabled.</summary>
public sealed record IsEnabledQueryTotpAuthenticators(Guid UserId) : IQueryCqrs<BoolDtoContracts>;
