using System.Text.Json;

namespace Nexid.Auth.Biometric.Application.Contracts;

/// <summary>
/// A modality service's answer. <see cref="Status"/> is the HTTP status; <see cref="Body"/> the JSON result or problem.
/// For verification/identification <c>decision</c> is <c>Match</c>, <c>NoMatch</c> or <c>Rejected</c>.
/// </summary>
public sealed record ModalityResultContracts(int Status, JsonElement Body)
{
    public bool IsSuccess => Status is >= 200 and < 300;
    public string? Decision => Str("decision");
    public string? ReasonCode => Str("reasonCode") ?? Str("code");
    public string? Reason => Str("reason") ?? Str("detail") ?? Str("title");
    public double? Score => Num("score");
    public double? Liveness => Num("liveness");
    public bool IsMatch => IsSuccess && Decision == "Match";

    public IReadOnlyList<(Guid SubjectId, Guid? UserId, double Score)> Candidates =>
        Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("candidates", out var c) && c.ValueKind == JsonValueKind.Array
            ? c.EnumerateArray().Select(x => (x.GetProperty("subjectId").GetGuid(),
                x.TryGetProperty("userId", out var u) && u.ValueKind == JsonValueKind.String ? u.GetGuid() : (Guid?)null,
                x.GetProperty("score").GetDouble())).ToList()
            : [];

    private string? Str(string name) =>
        Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private double? Num(string name) =>
        Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
}
