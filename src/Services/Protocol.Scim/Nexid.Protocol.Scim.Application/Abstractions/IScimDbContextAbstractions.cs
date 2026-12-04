using Microsoft.EntityFrameworkCore;
using Nexid.Protocol.Scim.Domain;

namespace Nexid.Protocol.Scim.Application.Abstractions;

public interface IScimDbContextAbstractions
{
    DbSet<ScimClient> Clients { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
