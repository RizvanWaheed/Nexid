using Microsoft.EntityFrameworkCore;
using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Protocol.LdapServer.Application.Abstractions;

public interface ILdapServerDbContextAbstractions
{
    DbSet<LdapApplicationConfig> Applications { get; }
    DbSet<LdapServiceAccount> ServiceAccounts { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
