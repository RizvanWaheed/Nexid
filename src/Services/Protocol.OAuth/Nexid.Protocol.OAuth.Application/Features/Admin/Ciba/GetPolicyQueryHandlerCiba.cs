using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.Ciba;

/// <summary>Handles <see cref="GetPolicyQueryCiba"/> (GET <c>/api/admin/oauth/ciba</c>: Backchannel authentication (CIBA) rules of the organisation).</summary>
public sealed class GetPolicyQueryHandlerCiba(CibaService ciba) : IQueryHandlerCqrs<GetPolicyQueryCiba, CibaPolicyViewContracts>
{
    public async Task<CibaPolicyViewContracts> HandleAsync(GetPolicyQueryCiba query, CancellationToken ct)
    {
        return await ciba.GetPolicyAsync(ct);
    }
}
