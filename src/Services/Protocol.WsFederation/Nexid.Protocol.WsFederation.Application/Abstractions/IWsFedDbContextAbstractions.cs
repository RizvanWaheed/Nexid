using Microsoft.EntityFrameworkCore;
using Nexid.Protocol.WsFederation.Domain;

namespace Nexid.Protocol.WsFederation.Application.Abstractions;

public interface IWsFedDbContextAbstractions
{
    DbSet<WsFedRelyingParty> RelyingParties { get; }
    DbSet<WsFedParticipation> Participations { get; }
    DbSet<WsFedSigningKey> SigningKeys { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
