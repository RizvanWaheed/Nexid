using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlFederation;

/// <summary>Handles <see cref="StartCommandSamlFederation"/>.</summary>
public sealed class StartCommandHandlerSamlFederation(SamlFederationInteractorServices federation) : ICommandHandlerCqrs<StartCommandSamlFederation, (SamlOutboundContracts Outbound, SpChallengeStateContracts State)>
{
    public Task<(SamlOutboundContracts Outbound, SpChallengeStateContracts State)> HandleAsync(StartCommandSamlFederation command, CancellationToken ct) =>
        federation.StartAsync(command.Tenant, command.Urls, command.IdentityProviderId, command.ReturnUrl, ct);
}
