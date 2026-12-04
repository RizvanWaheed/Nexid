using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Entitlements;

/// <summary>GET <c>/internal/entitlements/review-source</c>: Get review source.</summary>
public sealed record GetReviewSourceQueryEntitlements(Guid? ApplicationId, Guid? GroupId) : IQueryCqrs<List<ReviewSourceItemContracts>>;
