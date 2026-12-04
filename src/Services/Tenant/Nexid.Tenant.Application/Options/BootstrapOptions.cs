namespace Nexid.Tenant.Application.Options;

/// <summary>First tenant created on an empty installation when an admin password is configured (Nexid:Bootstrap).</summary>
public sealed class BootstrapOptions
{
    public const string Section = "Nexid:Bootstrap";

    public string Slug { get; set; } = "acme";
    public string Name { get; set; } = "Acme";
    public string AdminEmail { get; set; } = "admin@acme.test";
    public string? AdminPassword { get; set; }
    public string Plan { get; set; } = "Enterprise";
}
