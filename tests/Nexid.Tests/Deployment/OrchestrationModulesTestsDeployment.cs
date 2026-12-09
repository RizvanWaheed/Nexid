using System.Text.RegularExpressions;
using Nexid.Common.Deployment;

namespace Nexid.Tests.Deployment;

/// <summary>
/// Compose, Swarm and Aspire select modules from the same catalogue: each optional module is a Compose profile (plus
/// the profiles of the modules that require it, and "all"); the core has none; every service learns the list.
/// </summary>
public sealed partial class OrchestrationModulesTestsDeployment
{
    private static readonly string Root = FindRoot();

    [GeneratedRegex(@"^  (?<name>[a-z-]+):\n(?<body>(?:    .*\n|\n)*)", RegexOptions.Multiline)]
    private static partial Regex ServiceBlock();

    [GeneratedRegex(@"^    profiles: \[(?<list>[^\]]*)\]", RegexOptions.Multiline)]
    private static partial Regex Profiles();

    private static Dictionary<string, string[]?> ComposeProfiles()
    {
        var text = File.ReadAllText(Path.Combine(Root, "docker-compose.yml")).Replace("\r\n", "\n");
        var services = text[text.IndexOf("\nservices:\n", StringComparison.Ordinal)..];
        return ServiceBlock().Matches(services).ToDictionary(
            m => m.Groups["name"].Value,
            m => Profiles().Match(m.Groups["body"].Value) is { Success: true } p
                ? p.Groups["list"].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                : null);
    }

    [Fact]
    public void Compose_has_a_profile_per_optional_module_and_none_for_the_core()
    {
        var compose = ComposeProfiles();
        foreach (var module in ModuleCatalogDeployment.All)
        {
            Assert.True(compose.TryGetValue(module.Name, out var profiles), $"docker-compose.yml has no service {module.Name}");
            if (module.IsCore)
            {
                Assert.Null(profiles);
                continue;
            }
            Assert.NotNull(profiles);
            Assert.Contains(module.Name, profiles);
            Assert.Contains("all", profiles);
            foreach (var dependant in ModuleCatalogDeployment.All.Where(m => m.Requires.Contains(module.Name)))
                Assert.Contains(dependant.Name, profiles); // starting oidc starts oauth
            if (module.Kind == ModuleKindDeployment.Authorization) Assert.Contains(ModuleCatalogDeployment.AuthorizationGroup, profiles);
            if (module.Kind == ModuleKindDeployment.Biometrics) Assert.Contains(ModuleCatalogDeployment.BiometricsGroup, profiles);
        }
    }

    [Theory]
    [InlineData("docker-compose.yml")]
    [InlineData("deploy/docker-stack.yml")]
    public void Every_service_anchor_passes_the_module_list(string file)
    {
        var text = File.ReadAllText(Path.Combine(Root, file));
        Assert.Equal(2, Regex.Matches(text, @"^    Nexid__Modules: ", RegexOptions.Multiline).Count); // identity and authorization
    }

    [Fact]
    public void The_default_environment_runs_every_module()
    {
        var env = File.ReadAllText(Path.Combine(Root, ".env"));
        Assert.Matches(@"(?m)^COMPOSE_PROFILES=\w+,all\s*$", env);
        foreach (var engine in System.IO.Directory.GetFiles(Path.Combine(Root, "deploy", "db"), "*.env"))
            Assert.Matches(@"(?m)^COMPOSE_PROFILES=\w+,all\s*$", File.ReadAllText(engine));
    }

    [Fact]
    public void The_apphost_links_the_catalogue_and_passes_the_list()
    {
        var project = File.ReadAllText(Path.Combine(Root, "src", "Aspire", "Nexid.AppHost", "Nexid.AppHost.csproj"));
        Assert.Contains("ModuleCatalogDeployment.cs", project);
        Assert.Contains("DeployedModulesDeployment.cs", project);
        var appHost = File.ReadAllText(Path.Combine(Root, "src", "Aspire", "Nexid.AppHost", "AppHost.cs"));
        Assert.Equal(2, Regex.Matches(appHost, @"WithEnvironment\(""Nexid__Modules"", modulesValue\)").Count);
    }

    [Fact]
    public void Kustomize_has_the_core_in_base_and_a_component_per_optional_module()
    {
        var k8s = Path.Combine(Root, "deploy", "k8s");
        var baseKustomization = File.ReadAllText(Path.Combine(k8s, "base", "kustomization.yaml"));
        foreach (var module in ModuleCatalogDeployment.All)
        {
            if (module.IsCore)
            {
                Assert.Contains($"- {module.Name}.yaml", baseKustomization);
                Assert.False(System.IO.Directory.Exists(Path.Combine(k8s, "components", module.Name)), module.Name);
            }
            else
            {
                var component = Path.Combine(k8s, "components", module.Name);
                Assert.Contains("kind: Component", File.ReadAllText(Path.Combine(component, "kustomization.yaml")));
                var manifest = File.ReadAllText(Path.Combine(component, $"{module.Name}.yaml"));
                Assert.Contains($"name: {module.Name}\n", manifest.Replace("\r\n", "\n")); // the DNS name the services call
            }
        }
        Assert.Contains("Nexid__Modules=core", baseKustomization); // the core alone unless an overlay says otherwise
        Assert.Contains("Nexid__Modules=*", File.ReadAllText(Path.Combine(k8s, "overlays", "all", "kustomization.yaml")));
    }

    [Fact]
    public void The_helm_chart_knows_every_module_and_service()
    {
        var files = Path.Combine(Root, "deploy", "helm", "nexid", "files");
        var catalog = File.ReadAllText(Path.Combine(files, "catalog.yaml"));
        var services = File.ReadAllText(Path.Combine(files, "services.yaml"));
        foreach (var module in ModuleCatalogDeployment.All)
        {
            Assert.Contains($"\n- {module.Name}\n", catalog.Replace("\r\n", "\n"));
            Assert.Contains($"- name: {module.Name}\n", services.Replace("\r\n", "\n"));
        }
        // The chart resolves the list like DeployedModulesDeployment.Parse: same ignored names, plus "core".
        var helpers = File.ReadAllText(Path.Combine(Root, "deploy", "helm", "nexid", "templates", "_helpers.tpl"));
        foreach (var ignored in ModuleCatalogDeployment.IgnoredNames.Append(ModuleCatalogDeployment.CoreOnly))
            Assert.Contains($"\"{ignored}\"", helpers);
        Assert.Contains($"eq $name \"{ModuleCatalogDeployment.AuthorizationGroup}\"", helpers);
        Assert.Contains($"eq $name \"{ModuleCatalogDeployment.BiometricsGroup}\"", helpers);
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Nexid.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root (Nexid.slnx) not found.");
    }
}
