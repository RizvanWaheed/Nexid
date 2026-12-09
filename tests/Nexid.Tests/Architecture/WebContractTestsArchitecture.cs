using System.Text.RegularExpressions;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Gateway.Routing;

namespace Nexid.Tests.Architecture;

/// <summary>
/// The web console and the server agree on shared wire values: the login-method bit flags (an app's allowed methods,
/// biometric included) and every biometric URL the console calls is routed by the gateway to the service that owns it.
/// </summary>
public sealed partial class WebContractTestsArchitecture
{
    private static readonly string Root = FindRoot();

    [Fact]
    public void Login_method_flags_match_the_server()
    {
        var ts = File.ReadAllText(Path.Combine(Root, "web", "src", "app", "core", "models", "login-method-flags.ts"));
        var web = FlagPattern().Matches(ts).ToDictionary(m => m.Groups[1].Value, m => int.Parse(m.Groups[2].Value));
        var server = Enum.GetValues<LoginMethodsDomain>()
            .Where(v => v is not LoginMethodsDomain.None and not LoginMethodsDomain.All)
            .ToDictionary(v => v.ToString(), v => (int)v);
        Assert.Equal(server.OrderBy(p => p.Key), web.OrderBy(p => p.Key));
    }

    [Fact]
    public void Every_biometric_call_of_the_web_reaches_the_owning_service()
    {
        var ts = File.ReadAllText(Path.Combine(Root, "web", "src", "app", "core", "api-endpoints.ts"));
        var calls = UrlPattern().Matches(ts).Select(m => m.Groups[1].Value)
            .Where(u => u.Contains("/biometric", StringComparison.Ordinal))
            .Select(u => u.Replace("${account}", "/api/account").Replace("${admin}", "/api/admin").Replace("${auth}", "/api/auth")
                .Replace("${modality}", "face").Replace("${id}", Guid.Empty.ToString()).Replace("${subPath}", "/stats"))
            .ToList();
        Assert.NotEmpty(calls);
        foreach (var path in calls)
        {
            Assert.DoesNotContain("${", path, StringComparison.Ordinal);
            var owner = ServiceRoutesRouting.Table.Where(r => Matches(r.Path, path)).OrderBy(r => r.Order).Select(r => r.Service).FirstOrDefault();
            var expected = path.Contains("/subjects", StringComparison.Ordinal) ? ServiceNames.BioSubjects
                : path.Contains("/face", StringComparison.Ordinal) && !path.StartsWith("/api/account", StringComparison.Ordinal) ? ServiceNames.BioFace
                : ServiceNames.Biometric;
            Assert.True(owner == expected, $"{path} is routed to {owner ?? "nothing"}, expected {expected}");
        }
    }

    private static bool Matches(string template, string path)
    {
        var t = template.Trim('/').Split('/');
        var p = path.Trim('/').Split('/');
        for (var i = 0; i < t.Length; i++)
        {
            if (t[i].StartsWith("{**", StringComparison.Ordinal)) return true;
            if (i >= p.Length) return false;
            if (t[i].StartsWith('{')) continue;
            if (!string.Equals(t[i], p[i], StringComparison.OrdinalIgnoreCase)) return false;
        }
        return t.Length == p.Length;
    }

    [GeneratedRegex(@"^\s*(\w+):\s*(\d+),?\s*$", RegexOptions.Multiline)]
    private static partial Regex FlagPattern();

    [GeneratedRegex(@"`(\$\{(?:account|admin|auth)\}[^`]*)`")]
    private static partial Regex UrlPattern();

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Nexid.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repository root (Nexid.slnx) not found.");
    }
}
