namespace Nexid.Protocol.Saml.Domain;

public static class SamlStatusCodes
{
    private const string P = "urn:oasis:names:tc:SAML:2.0:status:";
    public const string Success = P + "Success";
    public const string Requester = P + "Requester";
    public const string Responder = P + "Responder";
    public const string AuthnFailed = P + "AuthnFailed";
    public const string InvalidNameIdPolicy = P + "InvalidNameIDPolicy";
    public const string NoPassive = P + "NoPassive";
    public const string NoAuthnContext = P + "NoAuthnContext";
    public const string RequestDenied = P + "RequestDenied";
    public const string PartialLogout = P + "PartialLogout";
    public const string UnknownPrincipal = P + "UnknownPrincipal";
    public const string RequestUnsupported = P + "RequestUnsupported";
}
