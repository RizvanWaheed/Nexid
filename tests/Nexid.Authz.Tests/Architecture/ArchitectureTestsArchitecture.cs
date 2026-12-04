using System.Text.RegularExpressions;

namespace Nexid.Authz.Tests.Architecture;

/// <summary>Clean Architecture and repository conventions, checked on the source tree.</summary>
public sealed partial class ArchitectureTestsArchitecture
{
    private static readonly string[] Services = ["Decision", "Rbac", "Groups", "Abac", "Rebac"];

    [GeneratedRegex(@"class\s+(\w+)\s*:\s*IEndpointHosting\b")]
    private static partial Regex EndpointClass();

    [GeneratedRegex(@"Include=""([^""]+)""")]
    private static partial Regex Include();

    private static IEnumerable<string> References(string csproj) => Include().Matches(File.ReadAllText(csproj)).Select(m => m.Groups[1].Value);

    [Theory]
    [MemberData(nameof(ServiceData))]
    public void Domain_depends_only_on_the_shared_kernel(string service)
    {
        var csproj = SourceLayoutArchitecture.Service(service, $"Nexid.Authz.{service}.Domain", $"Nexid.Authz.{service}.Domain.csproj");
        Assert.All(References(csproj), r => Assert.Matches(@"(SharedKernel|Expressions)\.csproj$|^Nexid\.Authz\.Tests$", r));
    }

    [Theory]
    [MemberData(nameof(ServiceData))]
    public void Application_does_not_depend_on_infrastructure_or_web(string service)
    {
        var csproj = SourceLayoutArchitecture.Service(service, $"Nexid.Authz.{service}.Application", $"Nexid.Authz.{service}.Application.csproj");
        Assert.DoesNotContain(References(csproj), r => r.Contains("Infrastructure") || r.Contains(".Web") || r.Contains(".Api"));
        var sources = System.IO.Directory.EnumerateFiles(Path.GetDirectoryName(csproj)!, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText);
        Assert.DoesNotContain(sources, s => s.Contains("using Microsoft.AspNetCore") || s.Contains($"Nexid.Authz.{service}.Infrastructure"));
    }

    [Fact]
    public void Every_endpoint_file_declares_exactly_one_endpoint_named_after_the_file()
    {
        var files = SourceLayoutArchitecture.Projects("*.cs").Where(f => f.Contains($"{Path.DirectorySeparatorChar}Endpoints{Path.DirectorySeparatorChar}")).ToList();
        Assert.NotEmpty(files);
        Assert.All(files, f =>
        {
            var classes = EndpointClass().Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value).ToList();
            Assert.True(classes.Count == 1, $"{f}: {classes.Count} endpoints");
            Assert.Equal(Path.GetFileNameWithoutExtension(f), classes[0]);
        });
    }

    [Fact]
    public void Every_service_database_has_its_own_schema()
    {
        var schemas = SourceLayoutArchitecture.Projects("*DbContext*.cs")
            .Select(f => Regex.Match(File.ReadAllText(f), @"SchemaName\s*=\s*""([a-z_]+)""").Groups[1].Value)
            .Where(s => s.Length > 0).ToList();
        Assert.Equal(Services.Length, schemas.Count);
        Assert.Equal(schemas.Count, schemas.Distinct().Count());
        Assert.All(schemas, s => Assert.StartsWith("authz_", s));
    }

    [Fact]
    public void Authorization_does_not_depend_on_identity_services()
    {
        var csprojs = SourceLayoutArchitecture.Projects("*.csproj").ToList();
        Assert.NotEmpty(csprojs);
        // Separate building blocks and service tokens: no authorization project (src/Services/Authz.*, src/Sdk/Nexid.Authz.Client,
        // src/SideCar/Authorization/Nexid.Authz.*)
        // references identity projects. Only the platform-neutral Nexid.Common.* building blocks are shared.
        Assert.All(csprojs, p => Assert.All(References(p).Where(r => r.EndsWith(".csproj", StringComparison.Ordinal)),
            r => Assert.Matches("^Nexid\\.(Authz|Common)\\.", Path.GetFileName(r.Replace('\\', '/')))));
    }

    [Fact]
    public void Building_blocks_live_in_src_SideCar_Authorization_and_are_layered()
    {
        Assert.False(System.IO.Directory.Exists(Path.Combine(SourceLayoutArchitecture.Root, "src", "Authorization")),
            "authorization services belong in src/Services/Authz.<Model>, the SDK in src/Sdk, the building blocks in src/SideCar/Authorization");
        Assert.False(System.IO.Directory.Exists(Path.Combine(SourceLayoutArchitecture.Root, "src", "BuildingBlocks")), "shared libraries moved from src/BuildingBlocks to src/SideCar");
        Assert.Equal(
            new[] { "Nexid.Authz.Application", "Nexid.Authz.Expressions", "Nexid.Authz.Infrastructure", "Nexid.Authz.SharedKernel", "Nexid.Authz.Web" },
            SourceLayoutArchitecture.BuildingBlockProjects().Select(p => Path.GetFileName(p)).ToArray());
        string[] Refs(string project) => References(SourceLayoutArchitecture.SideCar(project, $"{project}.csproj"))
            .Where(r => r.EndsWith(".csproj", StringComparison.Ordinal))
            .Select(r => Path.GetFileNameWithoutExtension(r.Replace('\\', '/'))).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "Nexid.Common.SharedKernel" }, Refs("Nexid.Authz.SharedKernel"));
        Assert.Empty(Refs("Nexid.Authz.Expressions"));
        Assert.Equal(new[] { "Nexid.Authz.SharedKernel", "Nexid.Common.Application" }, Refs("Nexid.Authz.Application"));
        Assert.Equal(new[] { "Nexid.Authz.Application", "Nexid.Common.Infrastructure" }, Refs("Nexid.Authz.Infrastructure"));
        Assert.Equal(new[] { "Nexid.Authz.Infrastructure", "Nexid.Common.Web" }, Refs("Nexid.Authz.Web"));
    }

    [Fact]
    public void Compose_and_swarm_run_every_authorization_service()
    {
        var compose = File.ReadAllText(Path.Combine(SourceLayoutArchitecture.Root, "docker-compose.yml"));
        var stack = File.ReadAllText(Path.Combine(SourceLayoutArchitecture.Root, "deploy", "docker-stack.yml"));
        Assert.All(Nexid.Authz.ServiceNames.All, name =>
        {
            Assert.Contains($"\n  {Nexid.Authz.ServiceNames.Host(name)}:", compose);
            Assert.Contains($"\n  {Nexid.Authz.ServiceNames.Host(name)}:", stack);
        });
    }

    [Fact]
    public void Services_live_in_src_Services_as_Authz_model() =>
        Assert.Equal(Services.Select(s => $"Authz.{s}").Order(StringComparer.Ordinal),
            SourceLayoutArchitecture.ServiceFolders().Select(d => Path.GetFileName(d)!).ToArray());

    [Fact]
    public void The_sdk_has_no_dependency_on_the_server() =>
        // Only the shared distributed-cache package (cache delivery of entitlements), which references no project itself.
        Assert.All(References(SourceLayoutArchitecture.Sdk("Nexid.Authz.Client", "Nexid.Authz.Client.csproj")).Where(r => r.EndsWith(".csproj", StringComparison.Ordinal)),
            r => Assert.Equal("Nexid.Common.Caching.csproj", Path.GetFileName(r.Replace('\\', '/'))));

    public static TheoryData<string> ServiceData() => new(Services);
}
