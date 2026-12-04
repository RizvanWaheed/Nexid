using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Privacy.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="RejectCommandPrivacyRequests"/> (POST <c>/api/admin/privacy/requests/{id:guid}/reject</c>: Reject a privacy request).</summary>
public sealed class RejectCommandHandlerPrivacyRequests(ICurrentUserSecurity me, DsarService dsar) : ICommandHandlerCqrs<RejectCommandPrivacyRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(RejectCommandPrivacyRequests command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        if (string.IsNullOrWhiteSpace(input.Notes)) throw new DomainValidationExceptionDomain("A legal reason for the refusal is required (LGPD art. 18 §4).");
        await dsar.RejectAsync(id, me.UserId, input.Notes.Trim(), ct);
        return OutcomeCqrs.NoContent();
    }
}
