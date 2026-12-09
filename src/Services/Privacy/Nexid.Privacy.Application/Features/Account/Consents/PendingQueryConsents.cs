using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Account.Consents;

/// <summary>GET <c>/api/account/privacy/consents/pending</c>: Purposes to ask about after sign-in.</summary>
public sealed record PendingQueryConsents : IQueryCqrs<IReadOnlyList<ConsentPurposeViewContracts>>;
