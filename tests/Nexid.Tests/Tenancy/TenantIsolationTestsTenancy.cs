using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Biometric.Domain;
using Nexid.Auth.Biometric.Infrastructure.Persistence;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Common.SharedKernel;
using Nexid.Tests.Persistence;

namespace Nexid.Tests.Tenancy;

/// <summary>
/// Tenant isolation of every identity service, offline: each tenant-owned entity is filtered by tenant in every query,
/// every entity that carries a TenantId is tenant-owned (or a listed platform table), and the write guard fills in the
/// tenant, refuses writes without one and blocks cross-tenant writes outside the system scope.
/// </summary>
public sealed class TenantIsolationTestsTenancy
{
    /// <summary>Platform tables that carry a tenant id for routing but are read across tenants by design.</summary>
    private static readonly HashSet<string> CrossTenantByDesign = new(StringComparer.Ordinal)
    {
        "EventEnvelopeMessaging", "DeadLetterMessaging", // the bus: the consumer enters the event's tenant itself
        "ConsumedAssertion", // replay cache keyed by the (globally unique) assertion id
    };

    public static TheoryData<string> ContextNames()
    {
        var data = new TheoryData<string>();
        foreach (var type in ProviderModelTestsPersistence.Contexts) data.Add(type.FullName!);
        return data;
    }

    [Theory]
    [MemberData(nameof(ContextNames))]
    public void Every_tenant_owned_entity_is_filtered_by_tenant(string contextName)
    {
        using var db = ProviderModelTestsPersistence.Create(DatabaseProvider.PostgreSql, ProviderModelTestsPersistence.Contexts.Single(t => t.FullName == contextName));
        var set = typeof(DbContext).GetMethods().Single(m => m.Name == nameof(DbContext.Set) && m.GetParameters().Length == 0);
        var unfiltered = new List<string>();
        foreach (var entity in db.Model.GetEntityTypes().Where(e => !e.IsOwned() && e.BaseType is null && typeof(ITenantOwnedDomain).IsAssignableFrom(e.ClrType)))
        {
            var query = (IQueryable)set.MakeGenericMethod(entity.ClrType).Invoke(db, null)!;
            // The SELECT list always names the column; only the WHERE clause proves the filter.
            var sql = query.ToQueryString();
            var where = sql.IndexOf("WHERE", StringComparison.OrdinalIgnoreCase);
            if (where < 0 || !sql[where..].Contains("TenantId", StringComparison.OrdinalIgnoreCase))
                unfiltered.Add(entity.ClrType.Name);
        }
        Assert.True(unfiltered.Count == 0, $"Not filtered by tenant: {string.Join(", ", unfiltered)}");
    }

    [Theory]
    [MemberData(nameof(ContextNames))]
    public void Every_entity_with_a_tenant_id_is_tenant_owned(string contextName)
    {
        using var db = ProviderModelTestsPersistence.Create(DatabaseProvider.PostgreSql, ProviderModelTestsPersistence.Contexts.Single(t => t.FullName == contextName));
        var missing = db.Model.GetEntityTypes()
            .Where(e => !e.IsOwned() && e.ClrType.GetProperty("TenantId") is not null && !typeof(ITenantOwnedDomain).IsAssignableFrom(e.ClrType))
            .Select(e => e.ClrType.Name)
            .Where(n => !CrossTenantByDesign.Contains(n) && !n.StartsWith("OpenIddict", StringComparison.Ordinal))
            .ToList();
        Assert.True(missing.Count == 0, $"Carry TenantId but are not ITenantOwnedDomain: {string.Join(", ", missing)}");
    }

    [Fact]
    public void A_new_row_takes_the_request_tenant()
    {
        var tenant = TenantScope();
        using var db = Context(tenant);
        var factor = new BiometricFactor { UserId = Guid.NewGuid(), Modality = "face" };
        db.Factors.Add(factor);
        Guard(db);
        Assert.Equal(tenant.TenantId, factor.TenantId);
    }

    [Fact]
    public void A_new_row_without_a_tenant_is_refused()
    {
        using var db = Context(new TenantContextTenancy());
        db.Factors.Add(new BiometricFactor { UserId = Guid.NewGuid(), Modality = "face" });
        var ex = Assert.Throws<InvalidOperationException>(() => Guard(db));
        Assert.Contains("tenant context is required", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Writing_another_tenants_row_is_blocked()
    {
        using var db = Context(TenantScope());
        var other = new BiometricFactor { TenantId = Guid.NewGuid(), UserId = Guid.NewGuid(), Modality = "face" };
        db.Factors.Attach(other).State = EntityState.Modified;
        Assert.Contains("Cross-tenant", Assert.Throws<InvalidOperationException>(() => Guard(db)).Message, StringComparison.Ordinal);
        db.Entry(other).State = EntityState.Deleted;
        Assert.Throws<InvalidOperationException>(() => Guard(db));
    }

    [Fact]
    public void The_system_scope_may_write_any_tenant()
    {
        var tenant = TenantScope();
        tenant.EnterSystemScope();
        using var db = Context(tenant);
        db.Factors.Attach(new BiometricFactor { TenantId = Guid.NewGuid(), UserId = Guid.NewGuid(), Modality = "face" }).State = EntityState.Modified;
        Guard(db);
    }

    private static TenantContextTenancy TenantScope()
    {
        var context = new TenantContextTenancy();
        context.Set(new TenantInfoTenancy(Guid.NewGuid(), "acme", "Acme", null, SubscriptionPlanDomain.Free, TenantStatusDomain.Active, new(), new(), new(), new()));
        return context;
    }

    private static BiometricAuthDbContextPersistence Context(TenantContextTenancy tenant)
    {
        var options = new DbContextOptionsBuilder<BiometricAuthDbContextPersistence>();
        options.UseNexidDatabase(new DatabaseOptionsProviders { Provider = DatabaseProvider.PostgreSql }, "Host=localhost;Database=nexid;Username=nexid;Password=x", "test", "Test");
        return new BiometricAuthDbContextPersistence(options.Options, tenant);
    }

    /// <summary>Runs the write guard of SaveChanges without a database.</summary>
    private static void Guard(TenantScopedDbContextPersistence db)
    {
        var guard = typeof(TenantScopedDbContextPersistence).GetMethod("GuardTenantWrites", BindingFlags.NonPublic | BindingFlags.Instance)!;
        try
        {
            guard.Invoke(db, null);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }
}
