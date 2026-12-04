namespace Nexid.Protocol.Scim.Domain;

/// <summary><c>attributePath op value</c>; <see cref="Value"/> is null for "pr".</summary>
public sealed record ScimComparison(string AttributePath, string Operator, string? Value);
