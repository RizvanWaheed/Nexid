using Nexid.Auth.SharedKernel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Messaging;
using Nexid.Auth.Security;
using System.Net;
using System.Text.Json;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>InternalJsonClient</c>.</summary>
[WireName("IInternalJsonClient")]
public interface IInternalJsonClientClientContracts
{
    Task<JsonElement?> GetAsync(string service, string path, CancellationToken ct = default);
}
