using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlSp;

/// <summary>Handles <see cref="AssertionConsumerServiceCommandSamlSp"/>.</summary>
public sealed class AssertionConsumerServiceCommandHandlerSamlSp(SamlFederationInteractorServices federation) : ICommandHandlerCqrs<AssertionConsumerServiceCommandSamlSp, FederationOutcomeContracts>
{
    public Task<FederationOutcomeContracts> HandleAsync(AssertionConsumerServiceCommandSamlSp command, CancellationToken ct) =>
        federation.CompleteAsync(command.Tenant, command.Urls, command.Envelope, command.State, ct);
}
