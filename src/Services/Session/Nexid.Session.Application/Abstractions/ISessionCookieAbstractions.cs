namespace Nexid.Session.Application.Abstractions;

/// <summary>Port for the opaque browser session cookie (implemented by the web host).</summary>
public interface ISessionCookieAbstractions
{
    string? Read();
    void Write(string token, DateTimeOffset? expires);
    void Clear();
}
