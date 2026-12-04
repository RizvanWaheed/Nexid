using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Groups.Domain;

namespace Nexid.Authz.Groups.Application.Abstractions;

/// <summary>Persistence port of the Groups service (implemented by <c>GroupsDbContextPersistence</c>).</summary>
public interface IGroupsDbContextAbstractions
{
    DbSet<Group> Groups { get; }
    DbSet<Membership> Memberships { get; }
    DbSet<GroupGrant> Grants { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
