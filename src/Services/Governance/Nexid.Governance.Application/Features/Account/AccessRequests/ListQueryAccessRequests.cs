using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Account.AccessRequests;

/// <summary>GET <c>/api/account/access-requests</c>: List my access requests.</summary>
public sealed record ListQueryAccessRequests : IQueryCqrs<List<MyAccessRequestViewContracts>>;
