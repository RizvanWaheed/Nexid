using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Admin.Reviews;

/// <summary>POST <c>/api/admin/reviews/{id:guid}/close</c>: Close a review campaign.</summary>
public sealed record CloseCommandReviews(Guid Id) : ICommandCqrs<RevokedCountResponseContracts>;
