using System.Text.RegularExpressions;

namespace Nexid.Tests.Architecture;

/// <summary>
/// CQRS rule: every endpoint dispatches a command or query (no business logic in the Api layer), every request type has
/// exactly one handler next to it, commands and queries live in Features/&lt;Surface&gt;/&lt;Resource&gt;/ of the
/// Application layer (or Infrastructure when the use case needs an infrastructure SDK), and handlers never touch HTTP.
/// </summary>
public sealed partial class CqrsLayoutTestsArchitecture
{
    private static readonly string Root = FindRoot();

    private static IEnumerable<string> FeatureFiles() =>
        System.IO.Directory.EnumerateDirectories(Path.Combine(Root, "src", "Services"), "Features", SearchOption.AllDirectories)
            .Where(d => !ServiceFoldersArchitecture.IsAuthorization(d))
            .SelectMany(d => System.IO.Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories));

    [Fact]
    public void Every_endpoint_dispatches_through_the_mediator()
    {
        var offenders = System.IO.Directory.EnumerateDirectories(Path.Combine(Root, "src", "Services"), "Endpoints", SearchOption.AllDirectories)
            .Where(d => !ServiceFoldersArchitecture.IsAuthorization(d))
            .SelectMany(d => System.IO.Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories))
            .Where(f => File.ReadAllText(f).Contains(": IEndpointHosting", StringComparison.Ordinal))
            .Where(f => !File.ReadAllText(f).Contains("IDispatcherCqrs dispatcher", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(Root, f))
            .ToList();
        Assert.True(offenders.Count == 0, "Endpoints not using IDispatcherCqrs: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Every_request_has_exactly_one_handler_in_the_same_folder()
    {
        var problems = new List<string>();
        foreach (var file in FeatureFiles())
        {
            var text = File.ReadAllText(file);
            var request = RequestDeclaration().Match(text);
            if (!request.Success) continue;
            var name = request.Groups["name"].Value;
            var handlerName = HandlerName(name, Path.GetFileName(Path.GetDirectoryName(file)!));
            var handlerFile = Path.Combine(Path.GetDirectoryName(file)!, handlerName + ".cs");
            if (!File.Exists(handlerFile)) { problems.Add($"{name}: no {handlerName}.cs"); continue; }
            var handler = File.ReadAllText(handlerFile);
            var expected = request.Groups["kind"].Value == "ICommandCqrs" ? "ICommandHandlerCqrs" : "IQueryHandlerCqrs";
            if (!Regex.IsMatch(handler, $@"class {handlerName}\b[^{{]*:\s*{expected}<{name},"))
                problems.Add($"{handlerName} does not implement {expected}<{name}, …>");
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Handlers_do_not_depend_on_HTTP()
    {
        var offenders = FeatureFiles()
            .Where(f => Path.GetFileName(f).Contains("Handler", StringComparison.Ordinal))
            .Where(f => HttpUsage().IsMatch(File.ReadAllText(f)))
            .Select(f => Path.GetRelativePath(Root, f))
            .ToList();
        Assert.True(offenders.Count == 0, "Handlers using ASP.NET Core HTTP types: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Query_handlers_read_through_the_read_side()
    {
        var offenders = new List<string>();
        foreach (var file in FeatureFiles().Where(f => Path.GetFileName(f).Contains("QueryHandler", StringComparison.Ordinal)))
        {
            var text = File.ReadAllText(file);
            var ctor = PrimaryConstructor().Match(text);
            if (!ctor.Success) continue;
            var args = Balanced(text, ctor.Index + ctor.Length - 1);
            if (Regex.IsMatch(args, @"\bI\w+DbContext\w*\s+\w+") && !args.Contains("[FromKeyedServices(DataSourcesCqrs.Read)]", StringComparison.Ordinal))
                offenders.Add(Path.GetRelativePath(Root, file));
        }
        Assert.True(offenders.Count == 0, "Query handlers on the read-write context: " + string.Join(", ", offenders));
    }

    [GeneratedRegex(@"public sealed record (?<name>\w+)\b[^;]*:\s*(?<kind>ICommandCqrs|IQueryCqrs)<")]
    private static partial Regex RequestDeclaration();

    [GeneratedRegex(@"\b(HttpContext|HttpRequest|HttpResponse|IResult|Results\.|TypedResults|Microsoft\.AspNetCore\.Http)\b")]
    private static partial Regex HttpUsage();

    [GeneratedRegex(@"class \w+QueryHandler\w*\(")]
    private static partial Regex PrimaryConstructor();

    /// <summary>
    /// Handler of a request. Types end with their folder name, so the handler of <c>CreateCommandUsers</c> in
    /// <c>Features/Admin/Users</c> is <c>CreateCommandHandlerUsers</c>.
    /// </summary>
    private static string HandlerName(string request, string folder) =>
        request.Length > folder.Length && request.EndsWith(folder, StringComparison.Ordinal)
            ? request[..^folder.Length] + "Handler" + folder
            : request + "Handler";

    /// <summary>Text between the parenthesis at <paramref name="open"/> and its match.</summary>
    private static string Balanced(string text, int open)
    {
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '(') depth++;
            else if (text[i] == ')' && --depth == 0) return text[(open + 1)..i];
        }
        return text[(open + 1)..];
    }

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Nexid.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repository root (Nexid.slnx) not found.");
    }
}
