using System.Net;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

public sealed class LdapClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Ldap), ILdapClientClientContracts
{
    /// <returns>A first-factor assertion, or null when no directory accepted the credentials.</returns>
    public async Task<string?> AuthenticateAsync(string login, string password, CancellationToken ct = default)
    {
        try
        {
            return (await PostAsync<AssertionResponseContracts>("internal/ldap/authenticate", new LdapAuthenticateRequestContracts(login, password), ct))?.Assertion;
        }
        catch (RemoteServiceExceptionDomain ex) when (ex.StatusCode is (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<bool> IsEnabledAsync(CancellationToken ct = default) =>
        (await GetAsync<BoolDtoContracts>("internal/ldap/enabled", ct))?.Value == true;
}
