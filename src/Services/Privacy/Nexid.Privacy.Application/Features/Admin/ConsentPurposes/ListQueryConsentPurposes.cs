using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

/// <summary>GET <c>/api/admin/privacy/purposes</c>: Processing purposes.</summary>
public sealed record ListQueryConsentPurposes(bool? IncludeRetired) : IQueryCqrs<IReadOnlyList<ConsentPurposeViewContracts>>;
