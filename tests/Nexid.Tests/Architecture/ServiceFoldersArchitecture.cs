namespace Nexid.Tests.Architecture;

/// <summary>
/// src/Services holds the identity services, the authorization services (<c>Authz.&lt;Model&gt;</c>) and the biometric
/// services (<c>Bio.&lt;Modality&gt;</c>, <c>Bio.Subjects</c>). The identity architecture rules apply to the identity services
/// only (biometric sign-in, <c>Auth.Biometric</c>, is one); the authorization and biometric services have their own rules
/// (Nexid.Authz.Tests, Nexid.Bio.Tests).
/// </summary>
internal static class ServiceFoldersArchitecture
{
    /// <summary>True for a path inside <c>src/Services/Authz.*</c>.</summary>
    public static bool IsAuthorization(string path) => ServiceFolder(path)?.StartsWith("Authz.", StringComparison.Ordinal) == true;

    /// <summary>True for a path inside <c>src/Services/Bio.*</c>.</summary>
    public static bool IsBiometric(string path) => ServiceFolder(path)?.StartsWith("Bio.", StringComparison.Ordinal) == true;

    /// <summary>True for a service with its own architecture rules (authorization or biometric).</summary>
    public static bool HasOwnRules(string path) => IsAuthorization(path) || IsBiometric(path);

    private static string? ServiceFolder(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .SkipWhile(part => part != "Services")
            .Skip(1)
            .FirstOrDefault();
}
