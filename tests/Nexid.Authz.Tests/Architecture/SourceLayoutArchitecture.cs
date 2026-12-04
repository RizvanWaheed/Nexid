namespace Nexid.Authz.Tests.Architecture;

internal static class SourceLayoutArchitecture
{
    public static readonly string Root = FindRoot();

    /// <summary>A path under <c>src/Services/Authz.&lt;Model&gt;</c>, where each authorization service lives beside the identity services.</summary>
    public static string Service(string model, params string[] parts) => Path.Combine([Root, "src", "Services", $"Authz.{model}", .. parts]);

    /// <summary>A path under <c>src/Sdk</c>, where the client packages live.</summary>
    public static string Sdk(params string[] parts) => Path.Combine([Root, "src", "Sdk", .. parts]);

    /// <summary>The authorization service folders: <c>src/Services/Authz.*</c>.</summary>
    public static IEnumerable<string> ServiceFolders() =>
        System.IO.Directory.EnumerateDirectories(Path.Combine(Root, "src", "Services"), "Authz.*").Order(StringComparer.Ordinal);

    /// <summary>A path under <c>src/SideCar/Authorization</c>, where the authorization building blocks (<c>Nexid.Authz.*</c>) live.</summary>
    public static string SideCar(params string[] parts) => Path.Combine([Root, "src", "SideCar", "Authorization", .. parts]);

    /// <summary>Project folders of the authorization building blocks: <c>src/SideCar/Authorization/Nexid.Authz.*</c>.</summary>
    public static IEnumerable<string> BuildingBlockProjects() =>
        System.IO.Directory.EnumerateDirectories(SideCar(), "Nexid.Authz.*").Order(StringComparer.Ordinal);

    /// <summary>Files of the authorization platform: its services, the SDK and its building blocks.</summary>
    public static IEnumerable<string> Projects(string pattern) =>
        ServiceFolders().Append(Sdk("Nexid.Authz.Client")).Concat(BuildingBlockProjects())
            .SelectMany(root => System.IO.Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories));

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Nexid.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repository root (Nexid.slnx) not found.");
    }
}
