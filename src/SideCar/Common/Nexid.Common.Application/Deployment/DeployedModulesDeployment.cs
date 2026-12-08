using Microsoft.Extensions.Configuration;

namespace Nexid.Common.Deployment;

/// <summary>
/// The modules this installation runs, from <c>Nexid:Modules</c>: a list of optional module names separated by commas,
/// spaces or semicolons (or a configuration array). The core modules are always included, and every module brings the
/// modules it requires (OIDC brings OAuth; an access-control model brings the decision point). <c>authz</c> selects all
/// authorization modules, <c>biometrics</c> all biometric modules. Empty, <c>*</c> or <c>all</c> means everything is deployed, which is the default.
/// <para>
/// Every service gets the same value. A call to a module that is not deployed then fails at once
/// (<c>ModuleNotDeployedExceptionDeployment</c>) instead of after timeouts and retries, and features that need it
/// are hidden or refused.
/// </para>
/// </summary>
public sealed class DeployedModulesDeployment
{
    public const string ConfigurationKey = "Nexid:Modules";

    private readonly HashSet<string> deployed;

    private DeployedModulesDeployment(bool everything, HashSet<string> deployed, IReadOnlyList<string> unknown)
    {
        Everything = everything;
        this.deployed = deployed;
        Unknown = unknown;
    }

    /// <summary>True when <c>Nexid:Modules</c> is not set (or is <c>*</c> / <c>all</c>): every module is deployed.</summary>
    public bool Everything { get; }

    /// <summary>Names in the setting that are not modules (typing mistakes); the service refuses to start with any.</summary>
    public IReadOnlyList<string> Unknown { get; }

    /// <summary>The deployed modules, core included, in catalogue order.</summary>
    public IReadOnlyList<ModuleDeployment> Modules =>
        ModuleCatalogDeployment.All.Where(m => IsDeployed(m.Name)).ToList();

    /// <summary>
    /// True if the module runs here. Names outside the catalogue (an external service) count as deployed, so only
    /// modules of Nexid are ever short-circuited.
    /// </summary>
    public bool IsDeployed(string name) =>
        Everything || ModuleCatalogDeployment.Find(name) is null || deployed.Contains(name);

    public static DeployedModulesDeployment All { get; } = new(true, [], []);

    public static DeployedModulesDeployment From(IConfiguration configuration)
    {
        var section = configuration.GetSection(ConfigurationKey);
        var items = section.GetChildren().Select(c => c.Value).Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
        return Parse(items.Count > 0 ? string.Join(',', items) : section.Value);
    }

    public static DeployedModulesDeployment Parse(string? value)
    {
        var names = (value ?? "")
            .Split([',', ';', ' ', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(n => n.ToLowerInvariant())
            .ToList();
        // Not set, "*" or "all": everything. Otherwise the core plus what is named ("core" or only database names: the core).
        if (names.Count == 0 || names.Contains("*") || names.Contains("all")) return All;
        names.RemoveAll(n => ModuleCatalogDeployment.IgnoredNames.Contains(n) || n == ModuleCatalogDeployment.CoreOnly);

        var unknown = new List<string>();
        var selected = new HashSet<string>(ModuleCatalogDeployment.Core.Select(m => m.Name), StringComparer.Ordinal);
        foreach (var name in names)
        {
            if (name == ModuleCatalogDeployment.AuthorizationGroup)
            {
                foreach (var m in ModuleCatalogDeployment.All.Where(m => m.Kind == ModuleKindDeployment.Authorization)) Add(m.Name);
            }
            else if (name == ModuleCatalogDeployment.BiometricsGroup)
            {
                foreach (var m in ModuleCatalogDeployment.All.Where(m => m.Kind == ModuleKindDeployment.Biometrics)) Add(m.Name);
            }
            else if (ModuleCatalogDeployment.Find(name) is null)
            {
                unknown.Add(name);
            }
            else
            {
                Add(name);
            }
        }
        return new DeployedModulesDeployment(false, selected, unknown);

        void Add(string name)
        {
            if (!selected.Add(name)) return;
            foreach (var required in ModuleCatalogDeployment.Find(name)!.Requires) Add(required);
        }
    }

    /// <summary>
    /// The canonical value for <c>Nexid:Modules</c>: the deployed optional modules, comma-separated; <c>*</c> for
    /// everything, <c>core</c> when no optional module runs (an empty value would mean everything).
    /// </summary>
    public override string ToString()
    {
        if (Everything) return "*";
        var optional = ModuleCatalogDeployment.All.Where(m => !m.IsCore && deployed.Contains(m.Name)).Select(m => m.Name).ToList();
        return optional.Count == 0 ? ModuleCatalogDeployment.CoreOnly : string.Join(',', optional);
    }
}
