using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Governance.Application.Contracts;
using Nexid.Governance.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>Handles <see cref="CreateCommandReviews"/> (POST <c>/api/admin/reviews</c>: Create an access review campaign).</summary>
public sealed class CreateCommandHandlerReviews(ICurrentUserSecurity me, AccessReviewService reviews, TimeProvider time) : ICommandHandlerCqrs<CreateCommandReviews, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandReviews command, CancellationToken ct)
    {
        var input = command.Input;
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 256) throw new DomainValidationExceptionDomain("Name is required (max 256).");
        if (input.DueAt <= time.GetUtcNow()) throw new DomainValidationExceptionDomain("The due date must be in the future.");
        var c = await reviews.CreateAsync(input.Name, input.ApplicationId, input.GroupId, input.ReviewerId, input.DueAt, input.RevokeUndecided, me.UserId, ct);
        return OutcomeCqrs.Created($"/api/admin/reviews/{c.Id}", new CreatedCampaignResponseContracts(c.Id, c.Items.Count));
    }
}
