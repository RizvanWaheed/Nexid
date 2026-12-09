using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>Handles <see cref="GetPolicyQueryClientRegistration"/> (GET <c>/api/admin/oauth/registration</c>: Client registration rules of the organisation).</summary>
public sealed class GetPolicyQueryHandlerClientRegistration(ClientRegistrationService registrations) : IQueryHandlerCqrs<GetPolicyQueryClientRegistration, RegistrationPolicyViewContracts>
{
    public async Task<RegistrationPolicyViewContracts> HandleAsync(GetPolicyQueryClientRegistration query, CancellationToken ct)
    {
        return await registrations.GetPolicyAsync(ct);
    }
}
