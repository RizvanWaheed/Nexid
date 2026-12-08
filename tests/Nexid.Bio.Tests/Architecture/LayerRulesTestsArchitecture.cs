using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Nexid.Bio.Tests.Architecture;

/// <summary>
/// Architecture rules of the biometric platform. Building blocks (src/SideCar/Biometrics) layer on the identity ones:
/// SharedKernel → Nexid.Auth.SharedKernel · Application → SharedKernel + Nexid.Auth.Application · Infrastructure →
/// Application + Nexid.Auth.Infrastructure · Web → SharedKernel + Nexid.Auth.Web · Modality → Infrastructure + Web.
/// Services (src/Services/Bio.*) use only their own layers and these blocks; every endpoint dispatches through CQRS.
/// </summary>
public sealed partial class LayerRulesTestsArchitecture
{
    private static readonly string Root = FindRoot();

    [Fact]
    public void Building_blocks_are_layered()
    {
        var bb = Path.Combine(Root, "src", "SideCar", "Biometrics");
        List<string> Refs(string p) => References(Path.Combine(bb, p, $"{p}.csproj"));
        Assert.Equal(new[] { "Nexid.Auth.SharedKernel" }, Refs("Nexid.Bio.SharedKernel"));
        Assert.Equal(new[] { "Nexid.Auth.Application", "Nexid.Bio.SharedKernel" }, Refs("Nexid.Bio.Application"));
        Assert.Equal(new[] { "Nexid.Auth.Infrastructure", "Nexid.Bio.Application" }, Refs("Nexid.Bio.Infrastructure"));
        Assert.Equal(new[] { "Nexid.Auth.Web", "Nexid.Bio.SharedKernel" }, Refs("Nexid.Bio.Web"));
        Assert.Equal(new[] { "Nexid.Bio.Infrastructure", "Nexid.Bio.Web" }, Refs("Nexid.Bio.Modality"));
    }

    public static TheoryData<string> ServiceProjects()
    {
        var data = new TheoryData<string>();
        foreach (var p in Directory.EnumerateDirectories(Path.Combine(Root, "src", "Services"), "Bio.*")
                     .SelectMany(d => Directory.EnumerateFiles(d, "*.csproj", SearchOption.AllDirectories)).Order())
            data.Add(Path.GetRelativePath(Root, p));
        return data;
    }

    [Theory]
    [MemberData(nameof(ServiceProjects))]
    public void Service_projects_follow_the_dependency_rule(string relativePath)
    {
        var name = Path.GetFileNameWithoutExtension(relativePath);
        var layer = name[(name.LastIndexOf('.') + 1)..];
        var service = name[..name.LastIndexOf('.')];
        string[] allowed = layer switch
        {
            "Domain" => ["Nexid.Bio.SharedKernel"],
            "Application" => [$"{service}.Domain", "Nexid.Auth.Application"],
            "Infrastructure" => [$"{service}.Application", "Nexid.Auth.Infrastructure", "Nexid.Bio.Infrastructure"],
            "Api" => [$"{service}.Infrastructure", "Nexid.Bio.Web", "Nexid.Bio.Modality"],
            _ => throw new Xunit.Sdk.XunitException($"{name}: unknown layer '{layer}'."),
        };
        var illegal = References(Path.Combine(Root, relativePath)).Except(allowed).ToList();
        Assert.True(illegal.Count == 0, $"{name} must not reference {string.Join(", ", illegal)}");
    }

    [Fact]
    public void Every_endpoint_dispatches_through_CQRS_and_maps_one_route()
    {
        var roots = new[] { Path.Combine(Root, "src", "SideCar", "Biometrics") }
            .Concat(Directory.EnumerateDirectories(Path.Combine(Root, "src", "Services"), "Bio.*"));
        var problems = roots
            .SelectMany(r => Directory.EnumerateFiles(r, "*.cs", SearchOption.AllDirectories))
            .Where(f => f.Contains($"{Path.DirectorySeparatorChar}Endpoints{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains(": IEndpointHosting", StringComparison.Ordinal))
            .Where(f => !File.ReadAllText(f).Contains("IDispatcherCqrs dispatcher", StringComparison.Ordinal) || MapCall().Matches(File.ReadAllText(f)).Count != 1)
            .Select(f => Path.GetRelativePath(Root, f))
            .ToList();
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Every_modality_service_is_hosted_by_the_modality_building_block()
    {
        foreach (var program in Directory.EnumerateDirectories(Path.Combine(Root, "src", "Services"), "Bio.*")
                     .Where(d => !d.EndsWith("Bio.Subjects", StringComparison.Ordinal))
                     .SelectMany(d => Directory.EnumerateFiles(d, "Program.cs", SearchOption.AllDirectories)))
        {
            var text = File.ReadAllText(program);
            Assert.Contains("builder.AddNexidBiometricModality(BiometricModalityDomain.", text, StringComparison.Ordinal);
            Assert.Contains("await app.UseNexidBiometricModalityAsync();", text, StringComparison.Ordinal);
        }
    }

    [GeneratedRegex(@"\bgroup\.Map(?:Get|Post|Put|Patch|Delete|Methods)\(")]
    private static partial Regex MapCall();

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
