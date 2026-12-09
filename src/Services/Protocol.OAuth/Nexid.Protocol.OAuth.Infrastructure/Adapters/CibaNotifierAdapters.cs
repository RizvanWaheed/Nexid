using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Options;

namespace Nexid.Protocol.OAuth.Infrastructure.Adapters;

/// <summary>
/// CIBA notifications. The user is reached through the OTP service, which owns the push devices, the confirmed SMS
/// numbers and the e-mail templates. The client (ping mode) is called directly: a POST of the <c>auth_req_id</c> with
/// its bearer token to the endpoint an administrator configured, without following redirects.
/// </summary>
public sealed class CibaNotifierAdapters(IInternalJsonClientClientContracts services, IHttpClientFactory factory, IOptions<CibaOptions> options)
    : ICibaNotifierAbstractions
{
    public const string HttpClientName = "nexid-ciba-ping";

    public async Task<CibaNotifyResultContracts> NotifyUserAsync(CibaNotifyRequestContracts request, CancellationToken ct)
    {
        var answer = await services.PostAsync(ServiceNames.Otp, "/internal/otp/approvals", request, ct);
        if (answer is not { ValueKind: JsonValueKind.Object } json) return new CibaNotifyResultContracts(0, false, false);
        return new CibaNotifyResultContracts(
            json.TryGetProperty("pushDevices", out var p) && p.TryGetInt32(out var devices) ? devices : 0,
            json.TryGetProperty("email", out var e) && e.ValueKind == JsonValueKind.True,
            json.TryGetProperty("sms", out var s) && s.ValueKind == JsonValueKind.True);
    }

    public async Task<bool> PingClientAsync(string endpoint, string bearer, string authReqId, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(options.Value.NotificationTimeout);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = JsonContent.Create(new Dictionary<string, string> { ["auth_req_id"] = authReqId }) };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
            using var response = await factory.CreateClient(HttpClientName).SendAsync(request, timeout.Token);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            return false;
        }
    }
}
