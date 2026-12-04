using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Auth.Hosting;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Kerberos.Api.Endpoints;

/// <summary>
/// GET /api/auth/kerberos challenges the browser with "WWW-Authenticate: Negotiate". A domain-joined browser answers with a
/// Kerberos ticket; others display the 401 body, which sends the user back to the login page.
/// </summary>
internal static class KerberosEndpointSupportCommon
{
    public const string Scheme = "Kerberos";
}
