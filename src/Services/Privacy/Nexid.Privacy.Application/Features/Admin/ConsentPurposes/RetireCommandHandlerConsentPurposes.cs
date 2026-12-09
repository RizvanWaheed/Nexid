using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

/// <summary>Handles <see cref="RetireCommandConsentPurposes"/> (DELETE <c>/api/admin/privacy/purposes/{id:guid}</c>: Retire a purpose (its consent records are kept).)</summary>
public sealed class RetireCommandHandlerConsentPurposes(ConsentService consents) : ICommandHandlerCqrs<RetireCommandConsentPurposes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RetireCommandConsentPurposes command, CancellationToken ct)
    {
        await consents.RetireAsync(command.Id, ct);
        return OutcomeCqrs.NoContent();
    }
}
