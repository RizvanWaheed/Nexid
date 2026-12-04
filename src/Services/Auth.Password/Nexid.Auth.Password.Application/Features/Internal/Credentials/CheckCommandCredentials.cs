using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Internal.Credentials;

/// <summary>POST <c>/internal/credentials/check</c>: Check.</summary>
public sealed record CheckCommandCredentials(CredentialCheckRequestContracts Req) : ICommandCqrs<CredentialCheckResultContracts>;
