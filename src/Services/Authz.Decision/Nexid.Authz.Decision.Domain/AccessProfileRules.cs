using System.Text.RegularExpressions;

namespace Nexid.Authz.Decision.Domain;

/// <summary>Validation of an access-control profile; returns every problem at once.</summary>
public static partial class AccessProfileRules
{
    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]{0,63}$")]
    private static partial Regex AttributeName();

    public static readonly IReadOnlyList<string> Models = ["abac", "rbac", "groups", "rebac"];

    public const int MinTokenBytes = 256;
    public const int MaxTokenBytesLimit = 16_384;
    public const int MinCacheSeconds = 60;
    public const int MaxCacheSeconds = 86_400;

    public static IReadOnlyList<string> Problems(AccessProfile p)
    {
        var problems = new List<string>();
        if (p.EnabledModels.Count == 0) problems.Add("enabledModels must name at least one model.");
        foreach (var m in p.EnabledModels.Where(m => !Models.Contains(m)))
            problems.Add($"Unknown model '{m}'. Use {string.Join(", ", Models)}.");
        if (p.EnabledModels.Distinct().Count() != p.EnabledModels.Count) problems.Add("enabledModels lists a model twice.");
        if (!Enum.IsDefined(p.Delivery)) problems.Add("delivery must be api, token or cache.");

        foreach (var c in p.Content.Where(c => !EntitlementContent.All.Contains(c)))
            problems.Add($"Unknown content '{c}'. Use {string.Join(", ", EntitlementContent.All)}.");
        foreach (var c in p.Content.Where(EntitlementContent.All.Contains))
            if (!AccessProfile.ContentSources[c].Any(p.Enabled))
                problems.Add($"Content '{c}' needs the {string.Join(" or ", AccessProfile.ContentSources[c])} model.");
        if (p.Delivery != EntitlementDelivery.Api && p.Content.Count == 0)
            problems.Add("Token and cache delivery need at least one kind of content.");

        if (p.Content.Contains(EntitlementContent.Attributes) && p.Attributes.Count == 0)
            problems.Add("Content 'attributes' needs the attribute names to deliver (attributes).");
        if (p.Attributes.Count > 50) problems.Add("At most 50 attributes.");
        foreach (var a in p.Attributes.Where(a => !AttributeName().IsMatch(a)))
            problems.Add($"Attribute name '{a}' must be letters, digits and _ (starting with a letter or _), at most 64 characters.");

        if (p.MaxTokenBytes is < MinTokenBytes or > MaxTokenBytesLimit)
            problems.Add($"maxTokenBytes must be {MinTokenBytes}–{MaxTokenBytesLimit}.");
        if (p.CacheSeconds is < MinCacheSeconds or > MaxCacheSeconds)
            problems.Add($"cacheSeconds must be {MinCacheSeconds}–{MaxCacheSeconds}.");
        return problems;
    }
}
