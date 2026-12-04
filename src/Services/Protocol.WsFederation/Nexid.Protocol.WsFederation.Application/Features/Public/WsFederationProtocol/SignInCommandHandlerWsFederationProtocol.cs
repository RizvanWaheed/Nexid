using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Services;

namespace Nexid.Protocol.WsFederation.Application.Features.Public.WsFederationProtocol;

/// <summary>Handles <see cref="SignInCommandWsFederationProtocol"/>.</summary>
public sealed class SignInCommandHandlerWsFederationProtocol(WsFedSignInInteractorServices signIn) : ICommandHandlerCqrs<SignInCommandWsFederationProtocol, WsFedOutcomeContracts>
{
    public Task<WsFedOutcomeContracts> HandleAsync(SignInCommandWsFederationProtocol command, CancellationToken ct) =>
        signIn.SignInAsync(command.Tenant, command.Urls, command.Request, command.Session, command.ReceivedAt, ct);
}
