using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth;
using Nexid.Common.Deployment;

namespace Nexid.Tests.Deployment;

/// <summary>Nexid:Modules: deploy what you need (docs/guides/server/deployment-profiles.md).</summary>
public sealed class DeployedModulesTestsDeployment
{
    private static readonly string[] CoreModules = ["gateway", "session", "directory", "tenant", "appregistry", "password", "audit"];

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("*")]
    [InlineData("all")]
    [InlineData("postgres,all")]
    [InlineData("sqlserver, *")]
    public void Empty_star_and_all_deploy_everything(string? value)
    {
        var modules = DeployedModulesDeployment.Parse(value);
        Assert.True(modules.Everything);
        Assert.All(ModuleCatalogDeployment.All, m => Assert.True(modules.IsDeployed(m.Name)));
        Assert.Equal("*", modules.ToString());
    }

    [Fact]
    public void The_core_is_always_deployed_and_nothing_else_unless_chosen()
    {
        var modules = DeployedModulesDeployment.Parse("totp");
        Assert.False(modules.Everything);
        Assert.All(CoreModules, m => Assert.True(modules.IsDeployed(m)));
        Assert.True(modules.IsDeployed("totp"));
        Assert.False(modules.IsDeployed("saml"));
        Assert.False(modules.IsDeployed("authz-decision"));
        Assert.Equal("totp", modules.ToString());
        Assert.Equal(CoreModules.Length + 1, modules.Modules.Count);
    }

    [Theory]
    [InlineData("core")]
    [InlineData("postgres")]          // COMPOSE_PROFILES with a database only: Compose starts the core only
    [InlineData("sqlserver;core")]
    public void Core_or_database_names_alone_mean_the_core_only(string value)
    {
        var modules = DeployedModulesDeployment.Parse(value);
        Assert.False(modules.Everything);
        Assert.Equal(CoreModules.Order(), modules.Modules.Select(m => m.Name).Order());
        Assert.Equal("core", modules.ToString()); // never empty: an empty value would mean every module
        Assert.Equal("core", DeployedModulesDeployment.Parse(modules.ToString()).ToString());
    }

    [Fact]
    public void A_module_brings_what_it_requires()
    {
        var oidc = DeployedModulesDeployment.Parse("oidc");
        Assert.True(oidc.IsDeployed("oauth"));
        Assert.Equal("oauth,oidc", oidc.ToString());

        var rbac = DeployedModulesDeployment.Parse("authz-rbac");
        Assert.True(rbac.IsDeployed("authz-decision"));
        Assert.False(rbac.IsDeployed("authz-groups"));
        Assert.False(rbac.IsDeployed("authz-abac"));
        Assert.False(rbac.IsDeployed("authz-rebac"));
    }

    [Fact]
    public void Authz_selects_every_authorization_module()
    {
        var modules = DeployedModulesDeployment.Parse("saml;AUTHZ");
        Assert.All(ServiceNames.Authorization, m => Assert.True(modules.IsDeployed(m)));
        Assert.True(modules.IsDeployed("saml"));
        Assert.False(modules.IsDeployed("oidc"));
    }

    [Fact]
    public void Separators_case_and_database_profiles_are_tolerated()
    {
        var modules = DeployedModulesDeployment.Parse(" Postgres ; LDAP  RADIUS\n,kerberos ");
        Assert.Empty(modules.Unknown);
        Assert.Equal("ldap,kerberos,radius", modules.ToString());
    }

    [Fact]
    public void Unknown_names_are_reported_and_refuse_to_start()
    {
        Assert.Equal(new[] { "samll" }, DeployedModulesDeployment.Parse("samll,totp").Unknown);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [DeployedModulesDeployment.ConfigurationKey] = "totp,samll" })
            .Build();
        var error = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddDeployedModules(configuration));
        Assert.Contains("samll", error.Message);
    }

    [Fact]
    public void Configuration_accepts_a_scalar_or_an_array()
    {
        IConfiguration Config(params (string Key, string Value)[] pairs) => new ConfigurationBuilder()
            .AddInMemoryCollection(pairs.ToDictionary(p => p.Key, p => (string?)p.Value))
            .Build();

        Assert.Equal("totp,saml", DeployedModulesDeployment.From(Config(("Nexid:Modules", "saml,totp"))).ToString());
        Assert.Equal("totp,saml", DeployedModulesDeployment.From(Config(("Nexid:Modules:0", "saml"), ("Nexid:Modules:1", "totp"))).ToString());
        Assert.True(DeployedModulesDeployment.From(Config()).Everything);
    }

    [Fact]
    public void Names_outside_the_catalogue_count_as_deployed()
    {
        // Only Nexid modules are ever short-circuited; an external client name is left alone.
        Assert.True(DeployedModulesDeployment.Parse("totp").IsDeployed("some-external-api"));
    }

    [Fact]
    public void The_catalogue_lists_every_service_once_with_known_requirements()
    {
        var names = ModuleCatalogDeployment.All.Select(m => m.Name).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Equal(ServiceNames.All.Concat(ServiceNames.Authorization).Order(), names.Order());
        Assert.Equal(CoreModules.Order(), ModuleCatalogDeployment.Core.Select(m => m.Name).Order());
        Assert.All(ModuleCatalogDeployment.All.SelectMany(m => m.Requires), r => Assert.NotNull(ModuleCatalogDeployment.Find(r)));
        Assert.All(ModuleCatalogDeployment.All.Where(m => m.Kind == ModuleKindDeployment.Authorization && m.Name != ModuleCatalogDeployment.AuthorizationDecision),
            m => Assert.Contains(ModuleCatalogDeployment.AuthorizationDecision, m.Requires));
        Assert.All(ModuleCatalogDeployment.Core, m => Assert.Empty(m.Requires));
    }

    [Fact]
    public void Every_protocol_maps_to_a_module()
    {
        foreach (var protocol in Enum.GetValues<Nexid.Auth.SharedKernel.AppProtocolDomain>())
        {
            Assert.NotNull(ModuleCatalogDeployment.Find(ServiceNames.Of(protocol)));
        }
    }
}
