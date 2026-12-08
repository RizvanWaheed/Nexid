using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Nexid.Auth;
using Nexid.Auth.Http;

namespace Nexid.Tests.Hosting;

/// <summary>
/// The Aspire AppHost is not started here (it needs Docker and the Aspire CLI bundle); these tests keep it in step with
/// the code: every service is orchestrated from an existing project with a launch profile, and the addresses Aspire
/// injects are the ones the service clients use.
/// </summary>
public sealed partial class AspireAppHostTestsHosting
{
    private static readonly string Root = FindRoot();
    private static readonly string AppHost = File.ReadAllText(Path.Combine(Root, "src", "Aspire", "Nexid.AppHost", "AppHost.cs"));

    // \b keeps AuthzService("rbac", …) out: those are matched by AuthzServiceCall.
    [GeneratedRegex("""\bService\("(?<name>[a-z-]+)", "(?<path>[^"]+\.csproj)"\)""")]
    private static partial Regex ServiceCall();

    private static Dictionary<string, string> Orchestrated() =>
        ServiceCall().Matches(AppHost).ToDictionary(m => m.Groups["name"].Value, m => m.Groups["path"].Value);

    [Fact]
    public void Orchestrates_the_gateway_and_every_service_once()
    {
        var names = ServiceCall().Matches(AppHost).Select(m => m.Groups["name"].Value).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Equal(ServiceNames.All.Order(), names.Order()); // All includes the gateway
    }

    [Fact]
    public void Every_orchestrated_project_exists_and_has_an_http_launch_profile()
    {
        var ports = new HashSet<string>();
        foreach (var (name, relative) in Orchestrated())
        {
            var project = Path.Combine(Root, "src", relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(project), $"{name}: {project}");
            var settings = Path.Combine(Path.GetDirectoryName(project)!, "Properties", "launchSettings.json");
            Assert.True(File.Exists(settings), $"{name}: launchSettings.json");
            using var json = JsonDocument.Parse(File.ReadAllText(settings));
            var url = json.RootElement.GetProperty("profiles").GetProperty("http").GetProperty("applicationUrl").GetString()!;
            Assert.StartsWith("http://localhost:", url);
            Assert.True(ports.Add(url), $"{name}: port {url} is used twice");
        }
        Assert.Contains("http://localhost:8080", ports); // gateway: public origin, WebAuthn origins, Angular proxy
    }

    [GeneratedRegex("""AuthzService\("(?<model>[a-z]+)", "(?<path>[^"]+\.csproj)"\)""")]
    private static partial Regex AuthzServiceCall();

    [Fact]
    public void Orchestrates_one_authorization_service_per_model_with_its_own_port()
    {
        var calls = AuthzServiceCall().Matches(AppHost).ToList();
        Assert.Equal(ServiceNames.Authorization.Order(), calls.Select(m => $"authz-{m.Groups["model"].Value}").Order());
        var ports = new HashSet<string>(Orchestrated().Values.Select(relative =>
            LaunchUrl(Path.Combine(Root, "src", relative.Replace('/', Path.DirectorySeparatorChar)))));
        foreach (var m in calls)
        {
            var project = Path.Combine(Root, "src", m.Groups["path"].Value.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(project), project);
            Assert.True(ports.Add(LaunchUrl(project)), $"{m.Groups["model"].Value}: port used twice");
        }
    }

    [Fact]
    public void Identity_and_authorization_share_the_development_service_token_key()
    {
        // The token endpoint (entitlement claims) and the console's access-profile page call the decision service with a
        // service token signed by the identity side; in Development both sides fall back to their built-in keys.
        static string Key(string relative)
        {
            var code = File.ReadAllText(Path.Combine(Root, "src", relative.Replace('/', Path.DirectorySeparatorChar)));
            return Regex.Match(code, "DevelopmentKey = \"([^\"]+)\"").Groups[1].Value;
        }
        var bridge = Key("SideCar/Authentication/Nexid.Auth.Infrastructure/Authorization/AuthorizationPlatformOptionsAuthorization.cs");
        var authz = Key("SideCar/Authorization/Nexid.Authz.Infrastructure/Security/InternalTokenOptionsSecurity.cs");
        Assert.NotEmpty(bridge);
        Assert.Equal(bridge, authz);
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(bridge) >= 32, "HS256 needs a key of at least 256 bits");
    }

    [Fact]
    public void Authorization_services_trust_the_gateway_origin_and_read_their_own_connection_string()
    {
        Assert.Contains("""WithEnvironment("Authz__Authentication__Authority", publicOrigin)""", AppHost);
        Assert.Contains("""WithReference(database.ConnectionString, connectionName: "Authz")""", AppHost);
        Assert.Contains("""connectionName: "Nexid")""", AppHost);
    }

    [Theory]
    [InlineData("oauth")]
    [InlineData("tenant")]
    public void Bridge_services_reference_the_decision_service_or_are_disconnected_from_it(string service)
    {
        // Both services call AddAuthorizationPlatform: with the authorization services on they need services__authz-decision
        // injected; with Nexid:Authorization=false they must be told, or every token request waits on a missing host.
        Assert.Matches(new Regex("""foreach \(var bridge in new\[\] \{[^}]*"%s"[^}]*\}\)\s*if \(services\.TryGetValue\(bridge, out var \w+\)\) \w+\.WithReference\(authzServices\["authz-decision"\]\)""".Replace("%s", service)), AppHost);
        var disconnected = AppHost[AppHost.IndexOf("else", AppHost.IndexOf("Nexid:Authorization\"", StringComparison.Ordinal), StringComparison.Ordinal)..];
        disconnected = disconnected[..disconnected.IndexOf("// ── Gateway", StringComparison.Ordinal)];
        Assert.Contains($"\"{service}\"", disconnected);
        Assert.Contains("Nexid__Authorization__Enabled", disconnected);
    }

    private static string LaunchUrl(string project)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(project)!, "Properties", "launchSettings.json")));
        return json.RootElement.GetProperty("profiles").GetProperty("http").GetProperty("applicationUrl").GetString()!;
    }

    [Theory]
    [InlineData(null, null, "http://session:8080/")]
    [InlineData(null, "http://localhost:5101", "http://localhost:5101/")]
    [InlineData("http://explicit:9000", "http://localhost:5101", "http://explicit:9000/")]
    public void Service_addresses_prefer_explicit_then_aspire_then_container_dns(string? explicitAddress, string? aspire, string expected)
    {
        var values = new Dictionary<string, string?>();
        if (explicitAddress is not null) values["Services:session"] = explicitAddress;
        if (aspire is not null) values["services__session__http__0".Replace("__", ":")] = aspire;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        Assert.Equal(expected, ServiceClientRegistrationHttp.BaseAddress(configuration, "session"));
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Nexid.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root (Nexid.slnx) not found.");
    }
}
