namespace Nexid.Protocol.LdapServer.Domain.Filters;

/// <summary>greaterOrEqual / lessOrEqual with case-ignore ordering.</summary>
public sealed record OrderingFilter(string Attribute, string Value, bool GreaterOrEqual) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry) =>
        entry.Get(Attribute).Any(v =>
        {
            var c = string.Compare(DirectoryEntry.Fold(v), DirectoryEntry.Fold(Value), StringComparison.OrdinalIgnoreCase);
            return GreaterOrEqual ? c >= 0 : c <= 0;
        });
}
