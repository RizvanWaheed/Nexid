using Nexid.Auth.SharedKernel;
using Nexid.Auth.Contracts;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>PrivacyClient</c>.</summary>
[WireName("IPrivacyClient")]
public interface IPrivacyClientClientContracts
{
    Task<DsarCountsDtoContracts> GetCountsAsync(CancellationToken ct = default);
}
