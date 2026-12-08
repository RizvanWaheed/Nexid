using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Tenancy;
using Nexid.Bio.Domain;
using Nexid.Bio.Persistence;
using Nexid.Bio.Services;
using Nexid.Bio.Subjects.Infrastructure.Persistence;
using Nexid.Common.Persistence;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Bio.Tests.Persistence;

/// <summary>The registry and every modality's model build and generate DDL on the four engines, offline.</summary>
public sealed class ProviderModelTestsPersistence
{
    private static readonly Dictionary<DatabaseProvider, string> ConnectionStrings = new()
    {
        [DatabaseProvider.PostgreSql] = "Host=localhost;Database=nexid;Username=nexid;Password=x",
        [DatabaseProvider.SqlServer] = "Server=localhost;Database=nexid;User Id=nexid;Password=x;TrustServerCertificate=True",
        [DatabaseProvider.Oracle] = "User Id=nexid;Password=x;Data Source=localhost:1521/FREEPDB1",
        [DatabaseProvider.MySql] = "Server=localhost;Database=nexid;Uid=nexid;Pwd=x",
    };

    public static TheoryData<DatabaseProvider, BiometricModalityDomain> Modalities()
    {
        var data = new TheoryData<DatabaseProvider, BiometricModalityDomain>();
        foreach (var provider in Enum.GetValues<DatabaseProvider>())
            foreach (var modality in Enum.GetValues<BiometricModalityDomain>())
                data.Add(provider, modality);
        return data;
    }

    [Theory]
    [MemberData(nameof(Modalities))]
    public void Modality_model_builds_and_generates_ddl(DatabaseProvider provider, BiometricModalityDomain modality)
    {
        var route = ModalityRoutesDomain.For(modality);
        var options = new DbContextOptionsBuilder<BiometricDbContextPersistence>();
        options.UseNexidDatabase(new DatabaseOptionsProviders { Provider = provider }, ConnectionStrings[provider], "test", "Test");
        using var db = new BiometricDbContextPersistence(options.Options, new TenantContextTenancy(), new CurrentModalityService(route));
        var script = db.Database.GenerateCreateScript();
        Assert.Contains("templates", script);
        Assert.Contains("subject_replicas", script);
        Assert.Equal(provider, db.Dialect().Provider);
    }

    [Theory]
    [InlineData(DatabaseProvider.PostgreSql)]
    [InlineData(DatabaseProvider.SqlServer)]
    [InlineData(DatabaseProvider.Oracle)]
    [InlineData(DatabaseProvider.MySql)]
    public void Registry_model_builds_and_generates_ddl(DatabaseProvider provider)
    {
        var options = new DbContextOptionsBuilder<SubjectsDbContextPersistence>();
        options.UseNexidDatabase(new DatabaseOptionsProviders { Provider = provider }, ConnectionStrings[provider], "test", "Test");
        using var db = new SubjectsDbContextPersistence(options.Options, new TenantContextTenancy());
        Assert.Contains("subjects", db.Database.GenerateCreateScript());
    }
}
