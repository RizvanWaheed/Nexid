namespace Nexid.Tenant.Application.Abstractions;

/// <summary>Reads DNS TXT records (implemented with a DNS resolver in Infrastructure).</summary>
public interface IDomainVerifierAbstractions
{
    Task<IReadOnlyList<string>> TxtRecordsAsync(string name, CancellationToken ct);
}
