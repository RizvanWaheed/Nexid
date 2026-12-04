using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Features.Admin.AccessRequests;

/// <summary>GET <c>/api/admin/access-requests</c>: List access requests.</summary>
public sealed record ListQueryAccessRequests(AccessRequestStatusDomain? Status) : IQueryCqrs<IEnumerable<AdminAccessRequestViewContracts>>;
