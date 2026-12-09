using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>GET <c>/api/admin/oauth/registration/tokens</c>: List initial access tokens.</summary>
public sealed record ListTokensQueryClientRegistration() : IQueryCqrs<IReadOnlyList<InitialAccessTokenViewContracts>>;
