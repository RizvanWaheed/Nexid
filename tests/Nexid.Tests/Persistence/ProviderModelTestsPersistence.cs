using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Nexid.Auth.Messaging;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Auth.Tenancy;
using Nexid.Common.Persistence;

namespace Nexid.Tests.Persistence;

/// <summary>
/// Builds every service DbContext (and the bus model) for every supported engine, offline, and generates its DDL:
/// catches unsupported mappings, identifier-length overflows and index-size problems before a database is involved.
/// </summary>
public sealed class ProviderModelTestsPersistence
{
    private static readonly Dictionary<DatabaseProvider, string> ConnectionStrings = new()
    {
        [DatabaseProvider.PostgreSql] = "Host=localhost;Database=nexid;Username=nexid;Password=x",
        [DatabaseProvider.SqlServer] = "Server=localhost;Database=nexid;User Id=nexid;Password=x;TrustServerCertificate=True",
        [DatabaseProvider.Oracle] = "User Id=nexid;Password=x;Data Source=localhost:1521/FREEPDB1",
        [DatabaseProvider.MySql] = "Server=localhost;Database=nexid;Uid=nexid;Pwd=x",
    };

    /// <summary>Every service context (listed explicitly so the assemblies are referenced).</summary>
    internal static readonly Type[] Contexts =
    [
        typeof(Nexid.AppRegistry.Infrastructure.Persistence.AppRegistryDbContextPersistence),
        typeof(Nexid.Audit.Infrastructure.Persistence.AuditDbContextPersistence),
        typeof(Nexid.Auth.Biometric.Infrastructure.Persistence.BiometricAuthDbContextPersistence),
        typeof(Nexid.Auth.Federation.Infrastructure.Persistence.FederationDbContextPersistence),
        typeof(Nexid.Auth.Kerberos.Infrastructure.Persistence.KerberosDbContextPersistence),
        typeof(Nexid.Auth.Ldap.Infrastructure.Persistence.LdapDbContextPersistence),
        typeof(Nexid.Auth.Otp.Infrastructure.Persistence.OtpDbContextPersistence),
        typeof(Nexid.Auth.Passkey.Infrastructure.Persistence.PasskeyDbContextPersistence),
        typeof(Nexid.Auth.Password.Infrastructure.Persistence.PasswordDbContextPersistence),
        typeof(Nexid.Auth.Totp.Infrastructure.Persistence.TotpDbContextPersistence),
        typeof(Nexid.Directory.Infrastructure.Persistence.DirectoryDbContextPersistence),
        typeof(Nexid.Governance.Infrastructure.Persistence.GovernanceDbContextPersistence),
        typeof(Nexid.Privacy.Infrastructure.Persistence.PrivacyDbContextPersistence),
        typeof(Nexid.Protocol.LdapServer.Infrastructure.Persistence.LdapServerDbContextPersistence),
        typeof(Nexid.Protocol.OAuth.Infrastructure.Persistence.OAuthDbContextPersistence),
        typeof(Nexid.Protocol.Oidc.Infrastructure.Persistence.OidcStoreDbContextPersistence),
        typeof(Nexid.Protocol.Radius.Infrastructure.Persistence.RadiusDbContextPersistence),
        typeof(Nexid.Protocol.Saml.Infrastructure.Persistence.SamlDbContextPersistence),
        typeof(Nexid.Protocol.Scim.Infrastructure.Persistence.ScimDbContextPersistence),
        typeof(Nexid.Protocol.WsFederation.Infrastructure.Persistence.WsFedDbContextPersistence),
        typeof(Nexid.Session.Infrastructure.Persistence.SessionDbContextPersistence),
        typeof(Nexid.Tenant.Infrastructure.Persistence.TenantDbContextPersistence),
    ];

    private static IEnumerable<Type> ContextTypes() => Contexts;

    public static TheoryData<DatabaseProvider, string> Cases()
    {
        var data = new TheoryData<DatabaseProvider, string>();
        foreach (var provider in Enum.GetValues<DatabaseProvider>())
            foreach (var type in ContextTypes())
                data.Add(provider, type.FullName!);
        return data;
    }

    internal static DbContext Create(DatabaseProvider provider, Type contextType)
    {
        var options = (DbContextOptionsBuilder)Activator.CreateInstance(typeof(DbContextOptionsBuilder<>).MakeGenericType(contextType))!;
        options.UseNexidDatabase(new DatabaseOptionsProviders { Provider = provider }, ConnectionStrings[provider], "test", "Test");
        return (DbContext)Activator.CreateInstance(contextType, options.Options, new TenantContextTenancy())!;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Service_model_builds_and_generates_ddl(DatabaseProvider provider, string contextType)
    {
        using var db = Create(provider, ContextTypes().Single(t => t.FullName == contextType));
        var dialect = SqlDialectsProviders.For(provider);
        Assert.Equal(provider, db.Dialect().Provider);

        var script = db.Database.GenerateCreateScript();
        Assert.False(string.IsNullOrWhiteSpace(script));

        foreach (var entity in db.Model.GetEntityTypes().Where(e => e.GetTableName() is not null && !e.IsMappedToJson()))
        {
            var table = entity.GetTableName()!;
            Assert.True(table.Length <= dialect.MaxIdentifierLength, $"{table} is longer than {dialect.MaxIdentifierLength}");
            if (!dialect.SupportsSchemas) Assert.Null(entity.GetSchema());
            var store = StoreObjectIdentifier.Table(table, entity.GetSchema());
            foreach (var index in entity.GetIndexes())
                Assert.True(index.GetDatabaseName(store)!.Length <= dialect.MaxIdentifierLength, $"index {index.GetDatabaseName(store)}");
            foreach (var property in entity.GetProperties())
                Assert.True(property.GetColumnName(store)!.Length <= dialect.MaxIdentifierLength, $"column {table}.{property.GetColumnName(store)}");
        }

        // The bus tables are mapped (not created) by service contexts.
        var events = db.Model.FindEntityType(typeof(EventEnvelopeMessaging))!;
        Assert.True(events.IsTableExcludedFromMigrations());
        Assert.Equal(dialect.MapTable(BusModelMessaging.Schema, "events"), (events.GetSchema(), events.GetTableName()!));
    }

    [Theory]
    [InlineData(DatabaseProvider.PostgreSql)]
    [InlineData(DatabaseProvider.SqlServer)]
    [InlineData(DatabaseProvider.Oracle)]
    [InlineData(DatabaseProvider.MySql)]
    public void Bus_model_generates_ddl(DatabaseProvider provider)
    {
        var options = new DbContextOptionsBuilder<BusDbContextMessaging>();
        options.UseNexidDatabase(new DatabaseOptionsProviders { Provider = provider }, ConnectionStrings[provider], BusModelMessaging.Schema, "bus");
        using var bus = new BusDbContextMessaging(options.Options);
        var script = bus.Database.GenerateCreateScript();
        Assert.Contains(SqlDialectsProviders.For(provider).MapTable(BusModelMessaging.Schema, "leases").Table, script);
        Assert.False(bus.Model.FindEntityType(typeof(EventEnvelopeMessaging))!.IsTableExcludedFromMigrations());
    }

    [Fact]
    public void MySql_index_keys_fit_in_3072_bytes()
    {
        foreach (var type in ContextTypes())
        {
            using var db = Create(DatabaseProvider.MySql, type);
            // PortableModel throws while building the model when a key cannot be brought under the limit.
            Assert.NotNull(db.Model);
        }
    }
}
