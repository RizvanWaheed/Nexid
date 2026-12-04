using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>Handles <see cref="IdpInitiatedSignOnCommandSamlIdp"/>.</summary>
public sealed class IdpInitiatedSignOnCommandHandlerSamlIdp(SamlSsoInteractorServices sso) : ICommandHandlerCqrs<IdpInitiatedSignOnCommandSamlIdp, SsoOutcomeContracts>
{
    public Task<SsoOutcomeContracts> HandleAsync(IdpInitiatedSignOnCommandSamlIdp command, CancellationToken ct) =>
        sso.IdpInitiatedAsync(command.Tenant, command.Urls, command.ApplicationId, command.RelayState, command.Session, ct);
}
