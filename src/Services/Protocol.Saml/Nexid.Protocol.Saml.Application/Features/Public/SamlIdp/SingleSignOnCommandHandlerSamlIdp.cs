using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>Handles <see cref="SingleSignOnCommandSamlIdp"/>.</summary>
public sealed class SingleSignOnCommandHandlerSamlIdp(SamlSsoInteractorServices sso) : ICommandHandlerCqrs<SingleSignOnCommandSamlIdp, SsoOutcomeContracts>
{
    public Task<SsoOutcomeContracts> HandleAsync(SingleSignOnCommandSamlIdp command, CancellationToken ct) =>
        sso.AuthnRequestAsync(command.Tenant, command.Urls, command.Envelope, command.ReceivedAt, command.Session, ct);
}
