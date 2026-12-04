using Nexid.Audit.Domain;
using Nexid.Audit.Application.Services;

namespace Nexid.Tests.Audit;

public sealed class AuditChainTestsAudit
{
    private static AuditEvent Event(long seq, string previous, string? data = "{\"a\":1}") => new()
    {
        TenantId = Guid.Parse("0195f1c4-0000-7000-8000-000000000001"),
        Sequence = seq,
        Timestamp = AuditChainServices.Normalize(new DateTimeOffset(2026, 11, 20, 9, 30, 15, TimeSpan.Zero).AddTicks(1234567)),
        SourceEventId = Guid.Parse("0195f1c4-0000-7000-8000-0000000000aa"),
        Service = "password",
        EventType = "user.login.succeeded",
        ActorId = "u1",
        Data = data,
        PreviousHash = previous,
    };

    [Fact]
    public void Hash_is_deterministic_and_chained()
    {
        var first = Event(1, AuditChainServices.Genesis);
        first.Hash = AuditChainServices.ComputeHash(first);
        var second = Event(2, first.Hash);
        second.Hash = AuditChainServices.ComputeHash(second);

        Assert.Equal(64, first.Hash.Length);
        Assert.Equal(first.Hash, AuditChainServices.ComputeHash(Event(1, AuditChainServices.Genesis)));
        Assert.NotEqual(first.Hash, second.Hash);
    }

    [Fact]
    public void Any_field_change_breaks_the_hash()
    {
        var e = Event(1, AuditChainServices.Genesis);
        var original = AuditChainServices.ComputeHash(e);
        e.Data = "{\"a\":2}";
        Assert.NotEqual(original, AuditChainServices.ComputeHash(e));
        e.Data = "{\"a\":1}";
        e.Service = "totp";
        Assert.NotEqual(original, AuditChainServices.ComputeHash(e));
    }

    [Fact]
    public void Field_boundaries_are_unambiguous()
    {
        var a = Event(1, AuditChainServices.Genesis);
        a.ActorId = "ab"; a.ActorDisplay = "c";
        var b = Event(1, AuditChainServices.Genesis);
        b.ActorId = "a"; b.ActorDisplay = "bc";
        Assert.NotEqual(AuditChainServices.ComputeHash(a), AuditChainServices.ComputeHash(b));
    }

    [Fact]
    public void Timestamps_are_truncated_to_postgres_precision()
    {
        var ts = AuditChainServices.Normalize(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(5)).AddTicks(7));
        Assert.Equal(0, ts.Ticks % 10);
        Assert.Equal(TimeSpan.Zero, ts.Offset);
    }
}
