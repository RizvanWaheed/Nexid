using DnsClient;
using Microsoft.Extensions.Logging;
using Nexid.Tenant.Application.Abstractions;

namespace Nexid.Tenant.Infrastructure.Adapters;

/// <summary>TXT lookups with the system's DNS resolvers (no cache: a record just added is seen at the next check).</summary>
public sealed class DnsDomainVerifierAdapters(ILogger<DnsDomainVerifierAdapters> logger) : IDomainVerifierAbstractions
{
    private static readonly LookupClient Client = new(new LookupClientOptions { UseCache = false, Timeout = TimeSpan.FromSeconds(5), Retries = 2 });

    public async Task<IReadOnlyList<string>> TxtRecordsAsync(string name, CancellationToken ct)
    {
        try
        {
            var result = await Client.QueryAsync(name, QueryType.TXT, cancellationToken: ct);
            return result.Answers.TxtRecords().SelectMany(r => r.Text).ToList();
        }
        catch (DnsResponseException ex)
        {
            logger.LogInformation("TXT lookup of {Name} failed: {Message}", name, ex.Message);
            return [];
        }
    }
}
