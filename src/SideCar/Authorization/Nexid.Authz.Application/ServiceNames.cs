namespace Nexid.Authz;

/// <summary>
/// Logical names of the authorization services. The engine names (<c>rbac</c>, <c>groups</c>, <c>abac</c>,
/// <c>rebac</c>) appear in bindings and decisions; inside Nexid every service runs as <c>authz-{name}</c>
/// (Aspire resource, container DNS name), see <see cref="Host"/>.
/// </summary>
public static class ServiceNames
{
    public const string HostPrefix = "authz-";

    public const string Decision = "decision";
    public const string Rbac = "rbac";
    public const string Groups = "groups";
    public const string Abac = "abac";
    public const string Rebac = "rebac";

    /// <summary>The policy engines the decision point can combine, in their default evaluation order.</summary>
    public static readonly IReadOnlyList<string> Engines = [Abac, Rbac, Groups, Rebac];

    public static readonly IReadOnlyList<string> All = [Decision, Rbac, Groups, Abac, Rebac];

    /// <summary><c>rbac</c> → <c>authz-rbac</c>: Aspire resource name, container DNS name and OpenTelemetry service name.</summary>
    public static string Host(string name) => HostPrefix + name;
}
