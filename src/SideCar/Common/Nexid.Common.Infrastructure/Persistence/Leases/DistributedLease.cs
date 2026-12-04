namespace Nexid.Common.Persistence.Leases;

/// <summary>A named, time-limited lock held by one process (the platform's lease table); expired leases can be taken over.</summary>
public sealed class DistributedLease
{
    public required string Name { get; set; }
    public required string Owner { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
