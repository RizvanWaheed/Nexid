using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Account.Consents;

/// <summary>Handles <see cref="RecordCommandConsents"/> (PUT <c>/api/account/privacy/consents</c>: Grant or withdraw consent.)</summary>
public sealed class RecordCommandHandlerConsents(ICurrentUserSecurity me, ConsentService consents) : ICommandHandlerCqrs<RecordCommandConsents, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RecordCommandConsents command, CancellationToken ct)
    {
        await consents.RecordAsync(me.UserId, command.Input, ct);
        return OutcomeCqrs.NoContent();
    }
}
