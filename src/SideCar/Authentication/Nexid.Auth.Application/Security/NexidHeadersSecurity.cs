namespace Nexid.Auth.Security;

public static class NexidHeadersSecurity
{
    /// <summary>Signed internal context token (never accepted from the Internet; the gateway strips it).</summary>
    public const string Context = "X-Nexid-Context";
    public const string Csrf = "X-Nexid-Csrf";
    public const string Tenant = "X-Tenant";
    public const string ActAs = "X-Nexid-Act-As";
}
