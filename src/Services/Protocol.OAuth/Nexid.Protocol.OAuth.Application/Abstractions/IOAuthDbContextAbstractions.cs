using Microsoft.EntityFrameworkCore;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Protocol.OAuth.Application.Abstractions;

public interface IOAuthDbContextAbstractions
{
    DbSet<OAuthClient> Clients { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
