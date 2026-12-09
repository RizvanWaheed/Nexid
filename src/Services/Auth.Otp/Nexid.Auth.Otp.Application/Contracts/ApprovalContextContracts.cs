using System.Text.Json;

namespace Nexid.Auth.Otp.Application.Contracts;

/// <summary>What the phone shows for a CIBA request: the application, the binding message, and what it asks for.</summary>
public sealed record ApprovalContextContracts(string Client, string? BindingMessage, IReadOnlyList<string> Scopes)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static ApprovalContextContracts? Parse(string? json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<ApprovalContextContracts>(json, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
