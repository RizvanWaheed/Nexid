using System.Text.RegularExpressions;

namespace Nexid.Tests.Architecture;

/// <summary>
/// Naming rule for every project of the solution (identity, authorization, gateway, AppHost and tests): a top-level type
/// declared in a folder of its project ends with the name of that folder —
/// <c>Nexid.Auth.SharedKernel/Domain/UnauthorizedExceptionDomain.cs</c>, <c>Endpoints/Admin/Groups/UpdateGroups.cs</c>,
/// <c>Features/Admin/Users/CreateCommandUsers.cs</c> with its handler <c>CreateCommandHandlerUsers.cs</c>. A name that
/// already ends with the folder name or its singular (<c>TokenService</c> in <c>Services</c>) is not repeated.
/// Exempt: files in the project root directory and <c>Program</c>. External names (integration events, OpenAPI schema ids)
/// do not carry the suffix: see <c>WireNames</c> in the shared kernels.
/// </summary>
public sealed partial class TypeNamingTestsArchitecture
{
    private static readonly string Root = FindRoot();

    [Fact]
    public void Every_type_ends_with_the_name_of_its_folder()
    {
        var problems = new List<string>();
        foreach (var file in SourceFiles())
        {
            var directory = Path.GetDirectoryName(file)!;
            if (System.IO.Directory.EnumerateFiles(directory, "*.csproj").Any()) continue; // project root
            var folder = Identifier(Path.GetFileName(directory));
            foreach (Match m in TopLevelType().Matches(File.ReadAllText(file)))
            {
                var name = m.Groups["name"].Value;
                if (name != "Program" && !EndsWithFolder(name, folder))
                    problems.Add($"{Path.GetRelativePath(Root, file)}: {name} → {name}{folder}");
            }
        }
        Assert.True(problems.Count == 0, $"{problems.Count} type(s) not named after their folder:{Environment.NewLine}" + string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void Files_are_named_after_their_type()
    {
        var problems = new List<string>();
        foreach (var file in SourceFiles())
        {
            var names = TopLevelType().Matches(File.ReadAllText(file)).Select(m => m.Groups["name"].Value).ToList();
            if (names.Count == 1 && names[0] != "Program" && names[0] != FileTypeName(file))
                problems.Add($"{Path.GetRelativePath(Root, file)} declares {names[0]}");
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    /// <summary>File name without extension and generic arity: <c>ICommandCqrs{TResult}.cs</c> → <c>ICommandCqrs</c>.</summary>
    private static string FileTypeName(string file) => Path.GetFileNameWithoutExtension(file).Split('{')[0];

    /// <summary>True when <paramref name="name"/> ends with <paramref name="folder"/> or its singular form.</summary>
    public static bool EndsWithFolder(string name, string folder) =>
        name.EndsWith(folder, StringComparison.Ordinal) || name.EndsWith(Singular(folder), StringComparison.Ordinal);

    private static string Singular(string word) =>
        word.EndsWith("ies", StringComparison.Ordinal) ? word[..^3] + "y"
        : word.EndsWith("sses", StringComparison.Ordinal) ? word[..^2]
        : word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) ? word[..^1]
        : word;

    private static string Identifier(string folder) =>
        string.Concat(folder.Where(char.IsLetterOrDigit)) is { Length: > 0 } id ? char.ToUpperInvariant(id[0]) + id[1..] : folder;

    private static IEnumerable<string> SourceFiles() =>
        new[] { "src", "tests" }
            .SelectMany(d => System.IO.Directory.EnumerateFiles(Path.Combine(Root, d), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

    // Top-level declarations start in column 0 (file-scoped namespaces); nested types are indented.
    [GeneratedRegex(@"(?m)^(?:public |internal |file )?(?:(?:sealed|static|abstract|partial|readonly|ref) )*(?:record (?:class |struct )?|class |interface |enum |struct )(?<name>[A-Z]\w*)")]
    private static partial Regex TopLevelType();

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Nexid.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repository root (Nexid.slnx) not found.");
    }
}
