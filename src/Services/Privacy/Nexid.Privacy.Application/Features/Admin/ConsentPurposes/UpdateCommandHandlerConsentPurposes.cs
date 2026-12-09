using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

/// <summary>Handles <see cref="UpdateCommandConsentPurposes"/> (PUT <c>/api/admin/privacy/purposes/{id:guid}</c>: Change a purpose (optionally asking every user again).)</summary>
public sealed class UpdateCommandHandlerConsentPurposes(ConsentService consents) : ICommandHandlerCqrs<UpdateCommandConsentPurposes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandConsentPurposes command, CancellationToken ct)
    {
        return OutcomeCqrs.Ok(await consents.UpdateAsync(command.Id, command.Input, ct));
    }
}
