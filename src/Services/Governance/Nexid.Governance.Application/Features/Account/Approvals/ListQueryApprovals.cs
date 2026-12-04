using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Account.Approvals;

/// <summary>GET <c>/api/account/approvals</c>: List approvals waiting for me.</summary>
public sealed record ListQueryApprovals : IQueryCqrs<IEnumerable<ApprovalViewContracts>>;
