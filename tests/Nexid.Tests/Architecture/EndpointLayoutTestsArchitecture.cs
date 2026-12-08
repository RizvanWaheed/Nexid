using System.Text.RegularExpressions;

namespace Nexid.Tests.Architecture;

/// <summary>
/// Endpoint layout rule. Every HTTP endpoint is one <c>IEndpointHosting</c> class in its own file:
/// <c>src/Services/{Service}/{Project}.Api/Endpoints/{Surface}/{Resource}/{Action}{Resource}.cs</c> (class <c>{Action}{Resource}</c>,
/// named after its folder like every type), with the namespace
/// <c>{Project}.Api.Endpoints.{Surface}.{Resource}</c>. It maps exactly one route on the route group of its surface
/// (Admin → MapAdminGroup, Account → MapUserGroup, Public → MapEdgeGroup, Internal → MapInternalGroup).
/// </summary>
public sealed partial class EndpointLayoutTestsArchitecture
{
    private static readonly string Root = FindRoot();

    private static readonly Dictionary<string, string> SurfaceGroups = new(StringComparer.Ordinal)
    {
        ["Admin"] = "MapAdminGroup",
        ["Account"] = "MapUserGroup",
        ["Public"] = "MapEdgeGroup",
        ["Internal"] = "MapInternalGroup",
    };

    public static TheoryData<string> EndpointFiles()
    {
        var data = new TheoryData<string>();
        foreach (var api in System.IO.Directory.EnumerateDirectories(Path.Combine(Root, "src", "Services"), "*.Api", SearchOption.AllDirectories).Order())
        {
            if (ServiceFoldersArchitecture.HasOwnRules(api)) continue; // own surfaces: Nexid.Authz.Tests, Nexid.Bio.Tests
            var endpoints = Path.Combine(api, "Endpoints");
            if (!System.IO.Directory.Exists(endpoints)) continue;
            foreach (var file in System.IO.Directory.EnumerateFiles(endpoints, "*.cs", SearchOption.AllDirectories).Order())
                if (File.ReadAllText(file).Contains(": IEndpointHosting", StringComparison.Ordinal))
                    data.Add(Path.GetRelativePath(Root, file));
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(EndpointFiles))]
    public void Each_endpoint_file_maps_exactly_one_route_on_its_surface_group(string relativePath)
    {
        var path = Path.Combine(Root, relativePath);
        var text = File.ReadAllText(path);
        var parts = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var endpointsIndex = Array.IndexOf(parts, "Endpoints");
        Assert.True(parts.Length == endpointsIndex + 4, $"{relativePath}: expected Endpoints/<Surface>/<Resource>/<Action><Resource>.cs");

        var api = parts[endpointsIndex - 1];
        var (surface, resource, action) = (parts[endpointsIndex + 1], parts[endpointsIndex + 2], Path.GetFileNameWithoutExtension(path));
        Assert.True(SurfaceGroups.ContainsKey(surface), $"{relativePath}: unknown surface folder '{surface}'");

        Assert.Matches($@"(?m)^namespace {Regex.Escape($"{api}.Endpoints.{surface}.{resource}")};", text);
        Assert.True(TypeNamingTestsArchitecture.EndsWithFolder(action, resource), $"{relativePath}: an endpoint is named <Action>{resource}");
        Assert.Matches($@"public sealed class {Regex.Escape(action)} : IEndpointHosting\b", text);
        Assert.Single(MapCall().Matches(text));
        Assert.Contains($"app.{SurfaceGroups[surface]}(", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Programs_register_endpoints_by_assembly_scan()
    {
        foreach (var program in System.IO.Directory.EnumerateFiles(Path.Combine(Root, "src", "Services"), "Program.cs", SearchOption.AllDirectories))
        {
            if (ServiceFoldersArchitecture.HasOwnRules(program)) continue;
            var endpoints = Path.Combine(Path.GetDirectoryName(program)!, "Endpoints");
            if (!System.IO.Directory.Exists(endpoints)) continue;
            var text = File.ReadAllText(program);
            Assert.Contains("app.MapEndpoints(typeof(Program).Assembly);", text, StringComparison.Ordinal);
            Assert.DoesNotMatch(@"app\.Map\w+Endpoints\(\)", text);
        }
    }

    [GeneratedRegex(@"\bgroup\.Map(?:Get|Post|Put|Patch|Delete|Methods)\(")]
    private static partial Regex MapCall();

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Nexid.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repository root (Nexid.slnx) not found.");
    }
}
