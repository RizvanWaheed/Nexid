namespace Nexid.Protocol.Scim.Domain;

/// <summary>An error returned in the SCIM error format (RFC 7644 §3.12).</summary>
public sealed class ScimException(int status, string? scimType, string detail) : Exception(detail)
{
    public int Status { get; } = status;
    public string? ScimType { get; } = scimType;

    public static ScimException InvalidFilter(string detail) => new(400, "invalidFilter", detail);
    public static ScimException InvalidValue(string detail) => new(400, "invalidValue", detail);
    public static ScimException InvalidPath(string detail) => new(400, "invalidPath", detail);
    public static ScimException NoTarget(string detail) => new(400, "noTarget", detail);
    public static ScimException NotFound(string what) => new(404, null, $"{what} not found.");
    public static ScimException Uniqueness(string detail) => new(409, "uniqueness", detail);
}
