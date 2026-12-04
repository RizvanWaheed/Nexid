using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Account.Mfa;

/// <summary>POST <c>/api/account/mfa/totp/setup</c>: Start authenticator app set-up.</summary>
public sealed record SetupTotpCommandMfa : ICommandCqrs<TotpSetupResponseContracts>;
