using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.OAuth.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;

/// <summary>Handles <see cref="CreateCommandAppOAuth"/> (POST <c>/api/admin/apps/{appId:guid}/oauth</c>: Configure the OAuth/OIDC client).</summary>
public sealed class CreateCommandHandlerAppOAuth(IAppRegistryClientClientContracts apps, ITenantContextTenancy tc, OAuthClientService clients) : ICommandHandlerCqrs<CreateCommandAppOAuth, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandAppOAuth command, CancellationToken ct)
    {
        var appId = command.AppId;
        var input = command.Input;
        var registered = await apps.GetAsync(appId, ct) ?? throw new NotFoundExceptionDomain("Application");
        if (registered.Protocol is not (AppProtocolDomain.Oidc or AppProtocolDomain.OAuth))
            throw new ConflictExceptionDomain($"This application uses {registered.Protocol}.");
        if (registered.Protocol == AppProtocolDomain.OAuth != (input.Kind == ApplicationKindDomain.Machine))
            throw new DomainValidationExceptionDomain("OAuth (machine-to-machine) applications use the Machine kind; OIDC applications use Web, SinglePage or Native.");
        var result = await clients.RegisterAsync(appId, tc.Require().Slug, registered.DisplayName, input, null, ct);
        return OutcomeCqrs.Created($"/api/admin/apps/{appId}/oauth", result);
    }
}
