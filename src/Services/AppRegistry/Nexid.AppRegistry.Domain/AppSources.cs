namespace Nexid.AppRegistry.Domain;

/// <summary>Who created an application.</summary>
public static class AppSources
{
    public const string Admin = "admin";

    /// <summary>The client registered itself (OAuth 2.0 Dynamic Client Registration, RFC 7591).</summary>
    public const string Dynamic = "dynamic";

    /// <summary>The client is identified by an https URL serving its metadata (OAuth Client ID Metadata Document).</summary>
    public const string MetadataDocument = "cimd";

    public static bool IsSelfRegistered(string source) => source is Dynamic or MetadataDocument;
}
