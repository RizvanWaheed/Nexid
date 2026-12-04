using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>Handles <see cref="SingleLogoutCommandSamlIdp"/>.</summary>
public sealed class SingleLogoutCommandHandlerSamlIdp(SamlLogoutInteractorServices logout) : ICommandHandlerCqrs<SingleLogoutCommandSamlIdp, LogoutOutcomeContracts>
{
    public Task<LogoutOutcomeContracts> HandleAsync(SingleLogoutCommandSamlIdp command, CancellationToken ct) =>
        logout.HandleAsync(command.Tenant, command.Urls, command.Envelope, ct);
}
