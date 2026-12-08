using Nexid.Bio.Domain;

namespace Nexid.Bio.Tests.Domain;

/// <summary>Replicas apply subject events idempotently and in order; deletion is a tombstone.</summary>
public sealed class SubjectReplicaTestsDomain
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_newer_change_is_applied()
    {
        var replica = SubjectReplica.Create(Guid.NewGuid(), "ext-1", null, BiometricSubjectStatusDomain.Active, T0);
        Assert.True(replica.Apply("ext-1", null, BiometricSubjectStatusDomain.Suspended, T0.AddMinutes(1)));
        Assert.False(replica.IsActive);
    }

    [Fact]
    public void A_stale_change_is_ignored()
    {
        var replica = SubjectReplica.Create(Guid.NewGuid(), "ext-1", null, BiometricSubjectStatusDomain.Suspended, T0.AddMinutes(5));
        Assert.False(replica.Apply("ext-1", null, BiometricSubjectStatusDomain.Active, T0));
        Assert.Equal(BiometricSubjectStatusDomain.Suspended, replica.Status);
    }

    [Fact]
    public void Deletion_is_a_tombstone_that_blocks_resurrection()
    {
        var replica = SubjectReplica.Create(Guid.NewGuid(), "ext-1", Guid.NewGuid(), BiometricSubjectStatusDomain.Active, T0);
        Assert.True(replica.MarkDeleted(T0.AddMinutes(1)));
        Assert.False(replica.MarkDeleted(T0.AddMinutes(2)));
        Assert.False(replica.Apply("ext-1", null, BiometricSubjectStatusDomain.Active, T0.AddMinutes(10)));
        Assert.True(replica.IsDeleted);
        Assert.False(replica.IsActive);
    }
}
