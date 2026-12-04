using Nexid.Protocol.LdapServer.Domain;
using Nexid.Protocol.LdapServer.Domain.Filters;

namespace Nexid.Protocol.LdapServer.Application.Contracts;

public sealed record LdapSearchRequestContracts(string BaseDn, SearchScope Scope, int SizeLimit, int TimeLimit, bool TypesOnly, LdapFilter Filter,
    IReadOnlyList<string> Attributes, LdapPagedControlContracts? Paging = null);
