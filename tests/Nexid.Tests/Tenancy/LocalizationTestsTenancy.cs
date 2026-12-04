using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Nexid.Auth.Email;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Features.Admin.TenantSettings;
using Nexid.Tenant.Infrastructure.Persistence;
using Nexid.Common.Persistence;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.Tenancy;

public sealed class LocalizationTestsTenancy
{
    [Fact]
    public void Ships_english_plus_the_25_keycloak_languages()
    {
        Assert.Equal(26, LocalesDomain.All.Count);
        Assert.Equal("en", LocalesDomain.Default);
        Assert.Equal(LocalesDomain.Codes.Count, LocalesDomain.Codes.Distinct().Count());
        Assert.True(LocalesDomain.All.Single(l => l.Code == "fa").RightToLeft);
        Assert.Single(LocalesDomain.All, l => l.RightToLeft);
    }

    [Theory]
    [InlineData("de", "de")]
    [InlineData("de-AT", "de")]
    [InlineData("pt_BR", "pt-BR")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("zh_Hans", "zh-Hans")]
    [InlineData("zh-TW", "zh-Hant")]
    [InlineData("ZH-hant", "zh-Hant")]
    [InlineData("in", "id")]
    [InlineData("xx", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Normalizes_tags_to_shipped_codes(string? tag, string? expected) => Assert.Equal(expected, LocalesDomain.Normalize(tag));

    [Fact]
    public void Resolves_ui_locales_then_profile_then_default()
    {
        var all = new LocalizationPolicyDomain();
        Assert.Equal("fr", all.Resolve("xx fr-CA de"));
        Assert.Equal("de", all.Resolve(null, "de-DE,en;q=0.8"));
        Assert.Equal("en", all.Resolve("xx"));

        var restricted = new LocalizationPolicyDomain { DefaultLocale = "pt-BR", SupportedLocales = ["pt-BR", "es"] };
        Assert.Equal("es", restricted.Resolve("fr es"));
        Assert.Equal("pt-BR", restricted.Resolve("de"));
        Assert.Equal(new[] { "pt-BR", "es" }, restricted.Normalized().SupportedLocales);
        Assert.Equal(LocalesDomain.Codes, all.Normalized().SupportedLocales);
    }

    [Fact]
    public void Tenant_snapshots_without_localization_default_to_english()
    {
        var t = new TenantInfoTenancy(Guid.NewGuid(), "acme", "Acme", null, SubscriptionPlanDomain.Free, TenantStatusDomain.Active, new(), new(), new(), new());
        Assert.Equal("en", t.Languages.DefaultLocale);
        Assert.Equal(LocalesDomain.Codes, t.Languages.Effective());
    }

    [Fact]
    public void Admin_settings_are_normalised_and_validated()
    {
        var v = UpdateLocalizationCommandHandlerTenantSettings.Validate(new LocalizationPolicyDomain { DefaultLocale = "pt_BR", SupportedLocales = ["es", "pt-br", "es"] });
        Assert.Equal("pt-BR", v.DefaultLocale);
        Assert.Equal(new[] { "pt-BR", "es" }, v.SupportedLocales); // shipped order, de-duplicated

        Assert.Empty(UpdateLocalizationCommandHandlerTenantSettings.Validate(new LocalizationPolicyDomain { DefaultLocale = "en", SupportedLocales = [.. LocalesDomain.Codes] }).SupportedLocales);
        Assert.Throws<DomainValidationExceptionDomain>(() => UpdateLocalizationCommandHandlerTenantSettings.Validate(new LocalizationPolicyDomain { DefaultLocale = "xx" }));
        Assert.Throws<DomainValidationExceptionDomain>(() => UpdateLocalizationCommandHandlerTenantSettings.Validate(new LocalizationPolicyDomain { DefaultLocale = "de", SupportedLocales = ["fr"] }));
        Assert.Throws<DomainValidationExceptionDomain>(() => UpdateLocalizationCommandHandlerTenantSettings.Validate(new LocalizationPolicyDomain { DefaultLocale = "en", SupportedLocales = ["en", "klingon"] }));
    }

    public static TheoryData<string> ShippedLocales()
    {
        var data = new TheoryData<string>();
        foreach (var code in LocalesDomain.Codes) data.Add(code);
        return data;
    }

    [Theory]
    [MemberData(nameof(ShippedLocales))]
    public void Every_language_has_a_complete_email_catalog(string code)
    {
        Assert.Empty(EmailTextEmail.MissingKeys(code));
        Assert.Equal(code, EmailTextEmail.For(code).Locale);
        var (subject, html) = EmailTemplatesEmail.ResetPassword("Nexid", "Acme <Corp>", "https://id.example/reset?x=1&y=2", code);
        Assert.Contains("Acme <Corp>", subject);
        Assert.Contains("<strong>Acme &lt;Corp&gt;</strong>", html);
        Assert.Contains($"lang=\"{code}\"", html);
        Assert.DoesNotContain("{tenant}", html);
        Assert.DoesNotContain("{product}", html);
    }

    [Fact]
    public void Unknown_email_locale_falls_back_to_english()
    {
        Assert.Equal("en", EmailTextEmail.For("xx").Locale);
        Assert.Contains("dir=\"rtl\"", EmailTemplatesEmail.Invitation("Nexid", "Acme", "https://x", "fa").Html);
    }

    [Theory]
    [InlineData(DatabaseProvider.PostgreSql)]
    [InlineData(DatabaseProvider.SqlServer)]
    [InlineData(DatabaseProvider.Oracle)]
    [InlineData(DatabaseProvider.MySql)]
    public void Tenant_localization_column_is_known_to_the_additive_schema_upgrade(DatabaseProvider provider)
    {
        var connection = provider switch
        {
            DatabaseProvider.PostgreSql => "Host=localhost;Database=nexid;Username=nexid;Password=x",
            DatabaseProvider.SqlServer => "Server=localhost;Database=nexid;User Id=nexid;Password=x;TrustServerCertificate=True",
            DatabaseProvider.Oracle => "User Id=nexid;Password=x;Data Source=localhost:1521/FREEPDB1",
            _ => "Server=localhost;Database=nexid;Uid=nexid;Pwd=x",
        };
        var options = new DbContextOptionsBuilder<TenantDbContextPersistence>();
        options.UseNexidDatabase(new DatabaseOptionsProviders { Provider = provider }, connection, "test", "Test");
        using var db = new TenantDbContextPersistence(options.Options, new TenantContextTenancy());
        var dialect = SqlDialectsProviders.For(provider);

        var tables = DatabaseInitializerPersistence.ModelColumns(db.GetService<IDesignTimeModel>().Model, dialect).ToList();
        var tenants = tables.Single(t => t.Columns.Any(c => c.Column == "Localization"));
        var (_, storeType) = tenants.Columns.Single(c => c.Column == "Localization");
        Assert.False(string.IsNullOrWhiteSpace(storeType));
        Assert.Contains("ADD", dialect.AddNullableColumn(tenants.Schema, tenants.Table, "Localization", storeType));
        Assert.Contains("{0}", dialect.ListColumns(tenants.Schema, tenants.Table).Sql);
    }
}
