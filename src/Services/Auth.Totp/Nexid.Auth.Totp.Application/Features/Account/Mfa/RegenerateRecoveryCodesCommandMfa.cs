using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>POST <c>/api/account/mfa/recovery-codes</c>: Create recovery code.</summary>
public sealed record RegenerateRecoveryCodesCommandMfa : ICommandCqrs<RecoveryCodesResponseContracts>;
