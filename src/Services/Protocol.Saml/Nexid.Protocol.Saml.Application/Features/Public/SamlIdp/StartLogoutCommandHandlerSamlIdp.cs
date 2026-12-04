using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>Handles <see cref="StartLogoutCommandSamlIdp"/>.</summary>
public sealed class StartLogoutCommandHandlerSamlIdp(SamlLogoutInteractorServices logout) : ICommandHandlerCqrs<StartLogoutCommandSamlIdp, LogoutOutcomeContracts>
{
    public Task<LogoutOutcomeContracts> HandleAsync(StartLogoutCommandSamlIdp command, CancellationToken ct) =>
        logout.StartAsync(command.Tenant, command.Urls, command.SessionId, command.ReturnUrl, ct);
}
