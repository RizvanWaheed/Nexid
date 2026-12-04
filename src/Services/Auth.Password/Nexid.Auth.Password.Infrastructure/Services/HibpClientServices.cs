using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Password.Application.Abstractions;

namespace Nexid.Auth.Password.Infrastructure.Services;

/// <summary>
/// Have I Been Pwned range client. Only the first 5 hex characters of the SHA-1 hash leave the process
/// (k-anonymity); responses are padded so their size does not leak the result.
/// </summary>
public sealed class HibpClientServices(HttpClient http, ILogger<HibpClientServices> logger) : IHibpClientAbstractions
{
    /// <returns>Breach count (0 = not found) or null when the service is unreachable.</returns>
    public async Task<int?> GetBreachCountAsync(string password, CancellationToken ct = default)
    {
        var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(password)));
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"range/{hash[..5]}");
            request.Headers.TryAddWithoutValidation("Add-Padding", "true");
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            return ParseCount(await response.Content.ReadAsStringAsync(ct), hash[5..]);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Have I Been Pwned range lookup failed");
            return null;
        }
    }

    internal static int ParseCount(string body, string suffix)
    {
        foreach (var line in body.AsSpan().EnumerateLines())
        {
            var separator = line.IndexOf(':');
            if (separator <= 0 || !line[..separator].Equals(suffix, StringComparison.OrdinalIgnoreCase)) continue;
            return int.TryParse(line[(separator + 1)..].Trim(), out var count) ? count : 0;
        }
        return 0;
    }
}
