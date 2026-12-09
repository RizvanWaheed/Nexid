using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Nexid.Auth.Tenancy;
using Nexid.Common.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Protocol.OAuth.Infrastructure.Persistence;

namespace Nexid.Tests.OAuth;

/// <summary>
/// Upgrading a schema created without migrations: columns added in 1.8 to existing OAuth clients are filled on existing
/// rows with the value a new client starts with, so a 1.7 client still reads (not NULL into a <c>bool</c>).
/// </summary>
public sealed class SchemaUpgradeTestsOAuth
{
    [Theory]
    [InlineData(DatabaseProvider.PostgreSql)]
    [InlineData(DatabaseProvider.SqlServer)]
    [InlineData(DatabaseProvider.Oracle)]
    [InlineData(DatabaseProvider.MySql)]
    public void Required_columns_added_to_existing_clients_are_backfilled(DatabaseProvider provider)
    {
        var connection = provider switch
        {
            DatabaseProvider.PostgreSql => "Host=localhost;Database=nexid;Username=nexid;Password=x",
            DatabaseProvider.SqlServer => "Server=localhost;Database=nexid;User Id=nexid;Password=x;TrustServerCertificate=True",
            DatabaseProvider.Oracle => "User Id=nexid;Password=x;Data Source=localhost:1521/FREEPDB1",
            _ => "Server=localhost;Database=nexid;Uid=nexid;Pwd=x",
        };
        var options = new DbContextOptionsBuilder<OAuthDbContextPersistence>();
        options.UseNexidDatabase(new DatabaseOptionsProviders { Provider = provider }, connection, "oauth", "Test");
        using var db = new OAuthDbContextPersistence(options.Options, new TenantContextTenancy());
        var model = db.GetService<IDesignTimeModel>().Model;
        var dialect = SqlDialectsProviders.For(provider);
        var clients = DatabaseInitializerPersistence.ModelColumns(model, dialect).Single(t => t.Columns.Any(c => c.Column == "RegistrationTokenHash"));

        Assert.Contains("admin", DatabaseInitializerPersistence.Backfill(model, clients.Schema, clients.Table, "Source"));
        Assert.Contains("delegation", DatabaseInitializerPersistence.Backfill(model, clients.Schema, clients.Table, "TokenExchangeMode"));
        Assert.NotNull(DatabaseInitializerPersistence.Backfill(model, clients.Schema, clients.Table, "TokenExchange"));
        Assert.Null(DatabaseInitializerPersistence.Backfill(model, clients.Schema, clients.Table, "RegistrationTokenHash")); // optional
        Assert.Null(DatabaseInitializerPersistence.Backfill(model, clients.Schema, clients.Table, "LastUsedAt"));
    }
}
