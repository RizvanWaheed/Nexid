using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Account.Consents;

/// <summary>GET <c>/api/account/privacy/consents</c>: The user's choices for each purpose.</summary>
public sealed record ListQueryConsents : IQueryCqrs<IReadOnlyList<MyConsentViewContracts>>;
