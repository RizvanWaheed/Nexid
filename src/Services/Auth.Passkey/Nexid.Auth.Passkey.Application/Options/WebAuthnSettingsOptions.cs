namespace Nexid.Auth.Passkey.Application.Options;

public sealed class WebAuthnSettingsOptions
{
    public const string Section = "Nexid:WebAuthn";

    /// <summary>Registrable domain the passkeys are bound to (e.g. "example.com").</summary>
    public string RelyingPartyId { get; set; } = "localhost";
    public string RelyingPartyName { get; set; } = "Nexid";
    public List<string> Origins { get; set; } = ["http://localhost:8080", "http://localhost:4200"];
}
