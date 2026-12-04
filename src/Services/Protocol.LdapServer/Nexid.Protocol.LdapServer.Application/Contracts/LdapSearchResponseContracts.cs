namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <param name="PagingCookie">Set when the request used the paged-results control (empty array = last page).</param>
public sealed record LdapSearchResponseContracts(IReadOnlyList<LdapSearchResultEntryContracts> Entries, LdapOperationResultContracts Done, byte[]? PagingCookie = null);
