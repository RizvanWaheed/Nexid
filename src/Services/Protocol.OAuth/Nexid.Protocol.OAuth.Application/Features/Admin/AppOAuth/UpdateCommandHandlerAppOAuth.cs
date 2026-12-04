using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.AppOAuth;

/// <summary>Handles <see cref="UpdateCommandAppOAuth"/> (PUT <c>/api/admin/apps/{appId:guid}/oauth</c>: Update OAuth of app).</summary>
public sealed class UpdateCommandHandlerAppOAuth(OAuthClientService clients) : ICommandHandlerCqrs<UpdateCommandAppOAuth, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandAppOAuth command, CancellationToken ct)
    {
        var appId = command.AppId;
        var input = command.Input;
        await clients.UpdateAsync(appId, input, ct);
        return OutcomeCqrs.NoContent();
    }
}
