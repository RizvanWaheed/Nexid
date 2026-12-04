using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Kerberos.Domain;

namespace Nexid.Auth.Kerberos.Application.Abstractions;

public interface IKerberosDbContextAbstractions
{
    DbSet<KerberosRealm> Realms { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
