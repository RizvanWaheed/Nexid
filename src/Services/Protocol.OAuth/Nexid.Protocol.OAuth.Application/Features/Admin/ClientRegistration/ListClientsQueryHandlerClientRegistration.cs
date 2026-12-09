using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>Handles <see cref="ListClientsQueryClientRegistration"/> (GET <c>/api/admin/oauth/registration/clients</c>: List self-registered clients).</summary>
public sealed class ListClientsQueryHandlerClientRegistration(ClientRegistrationService registrations) : IQueryHandlerCqrs<ListClientsQueryClientRegistration, IReadOnlyList<SelfRegisteredClientViewContracts>>
{
    public async Task<IReadOnlyList<SelfRegisteredClientViewContracts>> HandleAsync(ListClientsQueryClientRegistration query, CancellationToken ct)
    {
        return await registrations.ListClientsAsync(ct);
    }
}
