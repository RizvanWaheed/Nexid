using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Abstractions;

/// <summary>Reaches the user about a CIBA request (via the OTP service) and the client once the user has answered (ping mode).</summary>
public interface ICibaNotifierAbstractions
{
    Task<CibaNotifyResultContracts> NotifyUserAsync(CibaNotifyRequestContracts request, CancellationToken ct);

    /// <summary>CIBA ping: POSTs <c>{"auth_req_id": …}</c> to the client with its bearer token; false when delivery failed.</summary>
    Task<bool> PingClientAsync(string endpoint, string bearer, string authReqId, CancellationToken ct);
}
