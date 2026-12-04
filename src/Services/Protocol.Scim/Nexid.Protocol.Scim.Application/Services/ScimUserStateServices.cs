namespace Nexid.Protocol.Scim.Application.Services;

/// <summary>Mutable working copy of a user while a PUT/PATCH is applied.</summary>
public sealed class ScimUserStateServices
{
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string? DisplayName { get; set; }
    public string? GivenName { get; set; }
    public string? FamilyName { get; set; }
    public string? Department { get; set; }
    public string? Title { get; set; }
    public string? Phone { get; set; }
    public string? Locale { get; set; }
    public string? ExternalId { get; set; }
    public bool Active { get; set; } = true;
}
