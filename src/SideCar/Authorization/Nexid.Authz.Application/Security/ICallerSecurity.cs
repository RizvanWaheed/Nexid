namespace Nexid.Authz.Security;

/// <summary>Who is calling the API: an administrator, a policy enforcement point (application) or another Authz service.</summary>
public interface ICallerSecurity
{
    /// <summary><c>user:…</c>, <c>client:…</c> or <c>service:decision</c>; used in change history and decision logs.</summary>
    string Id { get; }
    bool IsService { get; }
}
