using Nexid.Auth.Security;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

/// <summary>Handles <see cref="CreateCommandConsentPurposes"/> (POST <c>/api/admin/privacy/purposes</c>: Add a processing purpose.)</summary>
public sealed class CreateCommandHandlerConsentPurposes(ConsentService consents) : ICommandHandlerCqrs<CreateCommandConsentPurposes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandConsentPurposes command, CancellationToken ct)
    {
        var purpose = await consents.CreateAsync(command.Input, ct);
        return OutcomeCqrs.Created($"/api/admin/privacy/purposes/{purpose.Id}", purpose);
    }
}
