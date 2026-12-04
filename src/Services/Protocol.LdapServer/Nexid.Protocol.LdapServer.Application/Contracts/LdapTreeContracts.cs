using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <summary>The cached subtree of one application, plus its ancestors (suffix, tenant), indexed by normalized DN.</summary>
public sealed class LdapTreeContracts(IReadOnlyList<DirectoryEntry> entries, DateTimeOffset generatedAt)
{
    private readonly Dictionary<string, DirectoryEntry> _byDn = entries.ToDictionary(e => e.Dn.Normalized, StringComparer.Ordinal);

    public IReadOnlyList<DirectoryEntry> Entries { get; } = entries;
    public DateTimeOffset GeneratedAt { get; } = generatedAt;

    public DirectoryEntry? Find(DistinguishedName dn) => _byDn.GetValueOrDefault(dn.Normalized);
}
