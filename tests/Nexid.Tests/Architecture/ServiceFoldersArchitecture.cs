namespace Nexid.Tests.Architecture;

/// <summary>
/// src/Services holds the identity services and, as <c>Authz.&lt;Model&gt;</c>, the authorization services. The identity
/// architecture rules apply to the identity services only; the authorization services have their own rules
/// (Nexid.Authz.Tests).
/// </summary>
internal static class ServiceFoldersArchitecture
{
    /// <summary>True for a path inside <c>src/Services/Authz.*</c>.</summary>
    public static bool IsAuthorization(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .SkipWhile(part => part != "Services")
            .Skip(1)
            .FirstOrDefault()?.StartsWith("Authz.", StringComparison.Ordinal) == true;
}
