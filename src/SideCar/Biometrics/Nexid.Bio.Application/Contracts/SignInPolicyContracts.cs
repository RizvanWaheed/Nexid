using System.Text.Json;

namespace Nexid.Bio.Contracts;

/// <summary>The organisation's biometric sign-in policy, as the biometric service publishes it (<c>/internal/login-options</c>).</summary>
public sealed record SignInPolicyContracts(bool Verify, bool Mfa, bool Identify, IReadOnlyList<string> Modalities, IReadOnlyList<string> IdentifyModalities,
    bool RequireLiveness, double IdentifyMargin)
{
    /// <summary>Biometric sign-in off (the biometric module is not deployed, or the policy is off): fail closed.</summary>
    public static readonly SignInPolicyContracts Off = new(false, false, false, [], [], true, 0.05);

    public static SignInPolicyContracts Parse(JsonElement? options)
    {
        if (options is not { ValueKind: JsonValueKind.Object } o || !Bool(o, "enabled")) return Off;
        return new SignInPolicyContracts(Bool(o, "verify"), Bool(o, "mfa"), Bool(o, "identify"), Strings(o, "modalities"), Strings(o, "identifyModalities"),
            !o.TryGetProperty("requireLiveness", out var l) || l.ValueKind != JsonValueKind.False,
            o.TryGetProperty("identifyMargin", out var m) && m.ValueKind == JsonValueKind.Number ? m.GetDouble() : 0.05);
    }

    private static bool Bool(JsonElement o, string name) => o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private static IReadOnlyList<string> Strings(JsonElement o, string name) =>
        o.TryGetProperty(name, out var a) && a.ValueKind == JsonValueKind.Array
            ? a.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList()
            : [];
}
