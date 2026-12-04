using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Services;

namespace Nexid.Protocol.WsFederation.Application.Features.Public.WsFederationProtocol;

/// <summary>Handles <see cref="SignOutCommandWsFederationProtocol"/>.</summary>
public sealed class SignOutCommandHandlerWsFederationProtocol(WsFedSignOutService signOut) : ICommandHandlerCqrs<SignOutCommandWsFederationProtocol, WsFedSignOutPlanContracts>
{
    public Task<WsFedSignOutPlanContracts> HandleAsync(SignOutCommandWsFederationProtocol command, CancellationToken ct) =>
        signOut.SignOutAsync(command.SessionId, command.Realm, command.Reply, command.Fallback, ct);
}
