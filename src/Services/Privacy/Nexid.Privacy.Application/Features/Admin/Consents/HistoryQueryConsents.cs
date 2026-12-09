using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.Consents;

/// <summary>GET <c>/api/admin/privacy/consents</c>: A user's consent history.</summary>
public sealed record HistoryQueryConsents(Guid UserId) : IQueryCqrs<IReadOnlyList<ConsentRecordViewContracts>>;
