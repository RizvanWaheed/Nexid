using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Account.PrivacyRequests;

/// <summary>GET <c>/api/account/privacy/requests</c>: List my privacy requests.</summary>
public sealed record ListQueryPrivacyRequests : IQueryCqrs<List<MyDsarViewContracts>>;
