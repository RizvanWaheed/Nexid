using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Decision.Domain;

public sealed record ResolvedBinding(string Name, IReadOnlyList<string> Engines, CombiningAlgorithm Algorithm);

public static class BindingResolver
{
    public const string DefaultName = "default";

    /// <summary>The most specific binding for the request, or the tenant default.</summary>
    public static ResolvedBinding Resolve(IEnumerable<EngineBinding> bindings, DecisionSettings settings, string resourceType, string action)
    {
        var best = bindings
            .Select(b => (Binding: b, Score: b.Specificity(resourceType, action)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Binding.Name, StringComparer.Ordinal)
            .Select(x => x.Binding)
            .FirstOrDefault();
        return best is null
            ? new ResolvedBinding(DefaultName, settings.DefaultEngines, settings.DefaultAlgorithm)
            : new ResolvedBinding(best.Name, best.Engines, best.Algorithm);
    }
}
