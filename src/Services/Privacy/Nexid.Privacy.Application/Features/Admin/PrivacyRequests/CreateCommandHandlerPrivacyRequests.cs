using System.Text;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="CreateCommandPrivacyRequests"/> (POST <c>/api/admin/privacy/requests</c>: Record a privacy request).</summary>
public sealed class CreateCommandHandlerPrivacyRequests(IDirectoryClientClientContracts directory, DsarService dsar) : ICommandHandlerCqrs<CreateCommandPrivacyRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandPrivacyRequests command, CancellationToken ct)
    {
        var input = command.Input;
        if (string.IsNullOrWhiteSpace(input.SubjectEmail)) throw new DomainValidationExceptionDomain("Subject e-mail is required.");
        var user = await directory.LookupAsync(input.SubjectEmail.Trim(), ct);
        var request = await dsar.SubmitAsync(user?.Id, input.SubjectEmail.Trim(), input.Type, input.Details, "admin", ct);
        return OutcomeCqrs.Created($"/api/admin/privacy/requests/{request.Id}", new RegisteredDsarResponseContracts(request.Id, user is not null));
    }
}
