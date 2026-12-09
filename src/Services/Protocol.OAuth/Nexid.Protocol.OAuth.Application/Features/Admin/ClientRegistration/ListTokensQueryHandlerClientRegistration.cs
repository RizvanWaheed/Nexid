using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>Handles <see cref="ListTokensQueryClientRegistration"/> (GET <c>/api/admin/oauth/registration/tokens</c>: List initial access tokens).</summary>
public sealed class ListTokensQueryHandlerClientRegistration(ClientRegistrationService registrations) : IQueryHandlerCqrs<ListTokensQueryClientRegistration, IReadOnlyList<InitialAccessTokenViewContracts>>
{
    public async Task<IReadOnlyList<InitialAccessTokenViewContracts>> HandleAsync(ListTokensQueryClientRegistration query, CancellationToken ct)
    {
        return await registrations.ListTokensAsync(ct);
    }
}
