using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="CompleteCommandPrivacyRequests"/> (POST <c>/api/admin/privacy/requests/{id:guid}/complete</c>: Complete a privacy request).</summary>
public sealed class CompleteCommandHandlerPrivacyRequests(ICurrentUserSecurity me, DsarService dsar) : ICommandHandlerCqrs<CompleteCommandPrivacyRequests, DsarStatusResponseContracts>
{
    public async Task<DsarStatusResponseContracts> HandleAsync(CompleteCommandPrivacyRequests command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        if (string.IsNullOrWhiteSpace(input.Notes)) throw new DomainValidationExceptionDomain("Describe how the request was fulfilled.");
        var r = await dsar.CompleteManuallyAsync(id, me.UserId, input.Notes.Trim(), ct);
        return new DsarStatusResponseContracts(r.Id, r.Status, r.CompletedAt);
    }
}
