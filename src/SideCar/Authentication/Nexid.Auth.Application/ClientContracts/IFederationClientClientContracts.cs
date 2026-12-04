using Nexid.Auth.SharedKernel;
using Nexid.Auth.Contracts;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>FederationClient</c>.</summary>
[WireName("IFederationClient")]
public interface IFederationClientClientContracts
{
    Task<IReadOnlyList<PublicProviderDtoContracts>> GetPublicProvidersAsync(CancellationToken ct = default);
}
