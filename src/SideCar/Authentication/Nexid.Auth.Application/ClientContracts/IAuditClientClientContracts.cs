using Nexid.Auth.SharedKernel;
using Nexid.Auth.Contracts;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>AuditClient</c>.</summary>
[WireName("IAuditClient")]
public interface IAuditClientClientContracts
{
    Task<AuditCountsDtoContracts> GetCountsAsync(CancellationToken ct = default);
}
