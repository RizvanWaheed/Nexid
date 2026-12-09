using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.Consents;

/// <summary>GET <c>/api/admin/privacy/consents/summary</c>: How many users granted or withdrew each purpose.</summary>
public sealed record SummaryQueryConsents : IQueryCqrs<IReadOnlyList<ConsentSummaryViewContracts>>;
