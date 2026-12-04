namespace Nexid.Auth.Security;

public sealed class InternalTokenOptionsSecurity
{
    public const string Section = "Nexid:Internal";

    /// <summary>Base64 key (≥ 256 bit) shared by the services through the secret store.</summary>
    public string? SigningKey { get; set; }
    /// <summary>Logical name of the running service; becomes the token issuer "nexid:{Service}".</summary>
    public string Service { get; set; } = "unknown";
}
