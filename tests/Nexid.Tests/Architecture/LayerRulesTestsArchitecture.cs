using System.Xml.Linq;

namespace Nexid.Tests.Architecture;

/// <summary>
/// Clean Architecture dependency rule, enforced on project references:
/// Domain → SharedKernel · Application → own Domain + Nexid.Auth.Application · Infrastructure → own Application +
/// Nexid.Auth.Infrastructure (+ shared protocol libraries) · Api → own Infrastructure + Nexid.Auth.Web.
/// No service references another service. The identity building blocks (Nexid.Auth.*) build on the platform-neutral
/// Nexid.Common.* projects in src/SideCar/Common, which reference no platform.
/// </summary>
public sealed class LayerRulesTestsArchitecture
{
    private static readonly string Root = FindRoot();

    public static TheoryData<string> ServiceProjects()
    {
        var data = new TheoryData<string>();
        foreach (var p in System.IO.Directory.EnumerateFiles(Path.Combine(Root, "src", "Services"), "*.csproj", SearchOption.AllDirectories).Order())
            if (!p.Contains($"{Path.DirectorySeparatorChar}Protocol.Shared{Path.DirectorySeparatorChar}") && !ServiceFoldersArchitecture.IsAuthorization(p))
                data.Add(Path.GetRelativePath(Root, p));
        return data;
    }

    [Theory]
    [MemberData(nameof(ServiceProjects))]
    public void Service_projects_follow_the_dependency_rule(string relativePath)
    {
        var path = Path.Combine(Root, relativePath);
        var name = Path.GetFileNameWithoutExtension(path);
        var layer = name[(name.LastIndexOf('.') + 1)..];
        var service = name[..name.LastIndexOf('.')];
        var references = References(path);

        string[] allowed = layer switch
        {
            "Domain" => ["Nexid.Auth.SharedKernel"],
            "Application" => [$"{service}.Domain", "Nexid.Auth.Application"],
            "Infrastructure" => [$"{service}.Application", "Nexid.Auth.Infrastructure", "Nexid.Protocols.OpenIddict", "Nexid.Protocols.Saml.Core"],
            "Api" => [$"{service}.Infrastructure", "Nexid.Auth.Web"],
            _ => throw new Xunit.Sdk.XunitException($"{name}: unknown layer '{layer}'."),
        };
        var illegal = references.Except(allowed).ToList();
        Assert.True(illegal.Count == 0, $"{name} must not reference {string.Join(", ", illegal)}");
        if (layer != "Domain") Assert.Contains(references, r => r.StartsWith(service, StringComparison.Ordinal));
    }

    [Fact]
    public void Inner_layers_do_not_depend_on_ASP_NET_Core()
    {
        foreach (var path in System.IO.Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.csproj", SearchOption.AllDirectories))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (!(name.EndsWith(".Domain", StringComparison.Ordinal) || name.EndsWith(".Application", StringComparison.Ordinal) || name is "Nexid.Auth.SharedKernel" or "Nexid.Common.SharedKernel")) continue;
            var xml = XDocument.Load(path);
            Assert.DoesNotContain(xml.Descendants("FrameworkReference"), f => (string?)f.Attribute("Include") == "Microsoft.AspNetCore.App");
            Assert.False(xml.Root!.Attribute("Sdk")?.Value.Contains("Web", StringComparison.Ordinal) == true, $"{name} must not use the Web SDK");
        }
    }

    [Fact]
    public void Building_blocks_are_layered()
    {
        var bb = Path.Combine(Root, "src", "SideCar", "Authentication");
        Assert.Equal(new[] { "Nexid.Common.SharedKernel" }, References(Path.Combine(bb, "Nexid.Auth.SharedKernel", "Nexid.Auth.SharedKernel.csproj")));
        Assert.Equal(new[] { "Nexid.Auth.SharedKernel", "Nexid.Common.Application" }, References(Path.Combine(bb, "Nexid.Auth.Application", "Nexid.Auth.Application.csproj")));
        Assert.Equal(new[] { "Nexid.Auth.Application", "Nexid.Common.Infrastructure" }, References(Path.Combine(bb, "Nexid.Auth.Infrastructure", "Nexid.Auth.Infrastructure.csproj")));
        Assert.Equal(new[] { "Nexid.Auth.Infrastructure", "Nexid.Common.Web" }, References(Path.Combine(bb, "Nexid.Auth.Web", "Nexid.Auth.Web.csproj")));
    }

    [Fact]
    public void Common_building_blocks_are_layered_and_platform_neutral()
    {
        var common = Path.Combine(Root, "src", "SideCar", "Common");
        Assert.Equal(
            new[] { "Nexid.Common.Application", "Nexid.Common.Caching", "Nexid.Common.Infrastructure", "Nexid.Common.SharedKernel", "Nexid.Common.Web" },
            System.IO.Directory.EnumerateDirectories(common).Select(d => Path.GetFileName(d)).Order(StringComparer.Ordinal).ToArray());
        List<string> Refs(string project) => References(Path.Combine(common, project, $"{project}.csproj"));
        Assert.Empty(Refs("Nexid.Common.SharedKernel"));
        Assert.Equal(new[] { "Nexid.Common.SharedKernel" }, Refs("Nexid.Common.Application"));
        Assert.Equal(new[] { "Nexid.Common.Application" }, Refs("Nexid.Common.Infrastructure"));
        Assert.Equal(new[] { "Nexid.Common.Infrastructure" }, Refs("Nexid.Common.Web"));
        Assert.Empty(Refs("Nexid.Common.Caching")); // shared distributed cache, also packed for the SDK

        // Platform-neutral: no Nexid.Auth.* / Nexid.Authz.* namespace in the code.
        var offenders = System.IO.Directory.EnumerateFiles(common, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(f), @"^\s*using\s+Nexid\.Authz?\.", System.Text.RegularExpressions.RegexOptions.Multiline))
            .Select(f => Path.GetRelativePath(Root, f))
            .ToList();
        Assert.True(offenders.Count == 0, string.Join(Environment.NewLine, offenders));
    }

    [Fact]
    public void Identity_projects_do_not_reference_the_authorization_building_blocks()
    {
        // src/SideCar also holds the authorization platform's building blocks (Nexid.Authz.*). Identity reaches
        // the authorization services only over HTTP (AuthorizationPlatformClient), never through their projects.
        var offenders = System.IO.Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Where(p => !Path.GetFileName(p).StartsWith("Nexid.Authz.", StringComparison.Ordinal))
            .SelectMany(p => References(p).Where(IsAuthorizationBuildingBlock).Select(r => $"{Path.GetFileNameWithoutExtension(p)} → {r}"))
            .ToList();
        Assert.True(offenders.Count == 0, string.Join(Environment.NewLine, offenders));
    }

    private static bool IsAuthorizationBuildingBlock(string project) =>
        File.Exists(Path.Combine(Root, "src", "SideCar", "Authorization", project, $"{project}.csproj")) && project.StartsWith("Nexid.Authz.", StringComparison.Ordinal);

    [Fact]
    public void Every_protocol_has_a_separate_service()
    {
        var services = System.IO.Directory.GetDirectories(Path.Combine(Root, "src", "Services")).Select(Path.GetFileName).ToHashSet();
        foreach (var expected in new[] { "Protocol.Oidc", "Protocol.OAuth", "Protocol.Saml", "Protocol.WsFederation", "Protocol.LdapServer", "Protocol.Radius",
                     "Protocol.Scim", "Auth.Kerberos", "Auth.Ldap", "AppRegistry" })
            Assert.Contains(expected, services);
    }

    private static List<string> References(string csproj) =>
        XDocument.Load(csproj).Descendants("ProjectReference")
            .Select(r => Path.GetFileNameWithoutExtension(((string)r.Attribute("Include")!).Replace('\\', Path.DirectorySeparatorChar)))
            .Order(StringComparer.Ordinal).ToList();

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Nexid.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repository root (Nexid.slnx) not found.");
    }
}
