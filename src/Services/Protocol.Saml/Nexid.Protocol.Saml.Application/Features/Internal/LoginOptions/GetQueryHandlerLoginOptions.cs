using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Internal.LoginOptions;

/// <summary>Handles <see cref="GetQueryLoginOptions"/> (GET <c>/internal/login-options</c>: List login options).</summary>
public sealed class GetQueryHandlerLoginOptions(IdentityProviderAdminService idps) : IQueryHandlerCqrs<GetQueryLoginOptions, IReadOnlyList<LoginOptionViewContracts>>
{
    public Task<IReadOnlyList<LoginOptionViewContracts>> HandleAsync(GetQueryLoginOptions query, CancellationToken ct)
    {
        return idps.LoginOptionsAsync(ct);
    }
}
