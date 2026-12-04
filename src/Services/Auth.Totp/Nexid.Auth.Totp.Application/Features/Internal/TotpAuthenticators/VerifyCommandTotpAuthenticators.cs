using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Internal.TotpAuthenticators;

/// <summary>POST <c>/internal/totp/{userId:guid}/verify</c>: Verify a TOTP code.</summary>
public sealed record VerifyCommandTotpAuthenticators(Guid UserId, TotpCheckRequestContracts Req) : ICommandCqrs<BoolDtoContracts>;
