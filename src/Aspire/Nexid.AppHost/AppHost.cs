// Nexid local orchestration with Aspire 17: one database engine (PostgreSQL, SQL Server, Oracle or MySQL), Redis,
// the gateway, the 20 identity microservices, the 5 authorization services (src/Services/Authz.*: decision, rbac, groups,
// abac, rebac), the 12 biometric services (src/Services/Auth.Biometric and Bio.*: sign-in, subject registry and one
// service per modality) and the Angular dev server, with the Aspire dashboard for logs, traces and metrics.
//
// Static check (no SDK or Docker needed): python3 scripts/verify-orchestration.py
//
//   aspire run --project src/Aspire/Nexid.AppHost                               # PostgreSQL (default)
//   aspire run --project src/Aspire/Nexid.AppHost -- --Nexid:Database=SqlServer # or Oracle, MySql
//
// Settings (appsettings.json, user secrets, command line or NEXID__… environment variables):
//   Nexid:Database       PostgreSql | SqlServer | Oracle | MySql
//   Nexid:WebDevServer   true = also run `npm run start` in web/ (ng serve on http://localhost:4200)
//   Nexid:GatewayPort    host port of the gateway (default 8080; the Angular proxy and WebAuthn origins expect 8080)
//   Nexid:Modules        the optional modules to run, e.g. "oidc,saml,totp,authz-rbac" (default * = all). The core
//                        (gateway, session, directory, tenant, appregistry, password, audit) always runs; a module brings
//                        what it requires (oidc → oauth, authz-* → authz-decision, bio-* → bio-subjects); "authz" = every
//                        authorization module, "biometrics" = every biometric module.
//                        Every service is told the same list. See docs/guides/server/deployment-profiles.md.
//   Nexid:Authorization  false = none of the authorization services, whatever Nexid:Modules says (default true)
//   Nexid:AuthzDevelopmentAuthentication  true = authorization APIs accept calls without a token (X-Authz-Tenant header);
//                        default false: they require Nexid access tokens for the audience nexid-authz
//   Nexid:Biometrics     false = none of the biometric services, whatever Nexid:Modules says (default true)
// Parameters (prompted by the dashboard or set under Parameters:…): admin-password, oracle-password.

using System.Net.Sockets;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Microsoft.Extensions.Configuration;
using Nexid.AppHost;
using Nexid.Common.Deployment;

var builder = DistributedApplication.CreateBuilder(args);

var engine = DatabaseEngine.Parse(builder.Configuration["Nexid:Database"]);
var gatewayPort = builder.Configuration.GetValue("Nexid:GatewayPort", 8080);
var publicOrigin = $"http://localhost:{gatewayPort}";

// ── Modules (deploy what you need) ─────────────────────────────────────────────────────────────────────────
var selected = DeployedModulesDeployment.From(builder.Configuration);
if (selected.Unknown.Count > 0)
    throw new InvalidOperationException($"Nexid:Modules: unknown module(s) {string.Join(", ", selected.Unknown)}.");
var authorizationOn = builder.Configuration.GetValue("Nexid:Authorization", true);
var biometricsOn = builder.Configuration.GetValue("Nexid:Biometrics", true);
bool Deployed(string module) =>
    selected.IsDeployed(module)
    && (authorizationOn || ModuleCatalogDeployment.Find(module)?.Kind != ModuleKindDeployment.Authorization)
    && (biometricsOn || ModuleCatalogDeployment.Find(module)?.Kind != ModuleKindDeployment.Biometrics);
var optional = ModuleCatalogDeployment.All.Where(m => !m.IsCore).ToList();
// The list every service gets, so calls to modules that do not run fail at once and the console hides them.
var modulesValue = optional.All(m => Deployed(m.Name)) ? "*"
    : optional.Any(m => Deployed(m.Name)) ? string.Join(',', optional.Where(m => Deployed(m.Name)).Select(m => m.Name))
    : ModuleCatalogDeployment.CoreOnly; // an empty value would mean every module

var adminPassword = builder.AddParameter("admin-password", "Nexid-Dev-Only-Pa55phrase!", secret: true);

// ── Infrastructure ──────────────────────────────────────────────────────────────────────────────────────────
var redis = builder.AddRedis("redis")
    .WithLifetime(ContainerLifetime.Persistent);

var database = NexidDatabase.Add(builder, engine);

// ── Services ────────────────────────────────────────────────────────────────────────────────────────────────
var services = new Dictionary<string, IResourceBuilder<DotnetProjectResource>>(StringComparer.Ordinal);

IResourceBuilder<DotnetProjectResource>? Service(string name, string relativePath)
{
    if (!Deployed(name)) return null; // not in Nexid:Modules
    var service = builder.AddDotnetProject(name, Path.Combine("..", "..", relativePath))
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
        .WithEnvironment("Nexid__Modules", modulesValue)
        .WithEnvironment("Database__Provider", engine.Provider)
        .WithEnvironment("Database__CreateDatabaseIfMissing", "true")
        .WithEnvironment("Database__StartupConnectAttempts", engine.StartupConnectAttempts.ToString())
        .WithEnvironment("Nexid__PublicOrigin", publicOrigin)
        .WithReference(database.ConnectionString, connectionName: "Nexid")
        .WithReference(redis, connectionName: "Redis")
        .WaitFor(database.Server)
        .WaitFor(redis)
        .WithHttpHealthCheck("/health/ready");
    services.Add(name, service);
    return service;
}

Service("session", "Services/Session/Nexid.Session.Api/Nexid.Session.Api.csproj");
Service("password", "Services/Auth.Password/Nexid.Auth.Password.Api/Nexid.Auth.Password.Api.csproj");
Service("totp", "Services/Auth.Totp/Nexid.Auth.Totp.Api/Nexid.Auth.Totp.Api.csproj");
// Development: SMS codes go to the log and the phone app polls (no gateway or push credentials needed to try them).
Service("otp", "Services/Auth.Otp/Nexid.Auth.Otp.Api/Nexid.Auth.Otp.Api.csproj")
    ?.WithEnvironment("Nexid__Otp__Sms__Provider", "Log")
    .WithEnvironment("Nexid__Otp__Push__Provider", "Polling");
Service("passkey", "Services/Auth.Passkey/Nexid.Auth.Passkey.Api/Nexid.Auth.Passkey.Api.csproj")
    ?.WithEnvironment("Nexid__WebAuthn__RelyingPartyId", "localhost")
    .WithEnvironment("Nexid__WebAuthn__Origins__0", publicOrigin)
    .WithEnvironment("Nexid__WebAuthn__Origins__1", "http://localhost:4200");
Service("federation", "Services/Auth.Federation/Nexid.Auth.Federation.Api/Nexid.Auth.Federation.Api.csproj");
Service("ldap", "Services/Auth.Ldap/Nexid.Auth.Ldap.Api/Nexid.Auth.Ldap.Api.csproj");
// SPNEGO needs a keytab (HTTP/<host>@REALM) and krb5.conf; without them the service starts and Windows sign-in reports
// "not available". Point Nexid:KerberosKeytab at a keytab to enable it (see docs/guides/getting-started/aspire.md).
var kerberos = Service("kerberos", "Services/Auth.Kerberos/Nexid.Auth.Kerberos.Api/Nexid.Auth.Kerberos.Api.csproj");
if (kerberos is not null && builder.Configuration["Nexid:KerberosKeytab"] is { Length: > 0 } keytab)
    kerberos.WithEnvironment("KRB5_KTNAME", keytab);

Service("appregistry", "Services/AppRegistry/Nexid.AppRegistry.Api/Nexid.AppRegistry.Api.csproj");
var oauth = Service("oauth", "Services/Protocol.OAuth/Nexid.Protocol.OAuth.Api/Nexid.Protocol.OAuth.Api.csproj");
var oidc = Service("oidc", "Services/Protocol.Oidc/Nexid.Protocol.Oidc.Api/Nexid.Protocol.Oidc.Api.csproj");
if (oidc is not null && oauth is not null) oidc.WaitFor(oauth); // OAuth creates the shared token store (oidc requires oauth)
Service("saml", "Services/Protocol.Saml/Nexid.Protocol.Saml.Api/Nexid.Protocol.Saml.Api.csproj");
Service("wsfed", "Services/Protocol.WsFederation/Nexid.Protocol.WsFederation.Api/Nexid.Protocol.WsFederation.Api.csproj");
Service("ldapserver", "Services/Protocol.LdapServer/Nexid.Protocol.LdapServer.Api/Nexid.Protocol.LdapServer.Api.csproj")
    ?.WithEnvironment("Nexid__LdapServer__RequireSecureBind", "false") // local evaluation only
    .WithEnvironment("Nexid__LdapServer__PublicHost", "localhost")
    .WithEndpoint(port: 3389, targetPort: 3389, scheme: "ldap", name: "ldap", isProxied: false);
Service("radius", "Services/Protocol.Radius/Nexid.Protocol.Radius.Api/Nexid.Protocol.Radius.Api.csproj")
    ?.WithEnvironment("Nexid__Radius__PublicHost", "localhost")
    .WithEndpoint(port: 1812, targetPort: 1812, scheme: "radius", name: "radius", isProxied: false, protocol: ProtocolType.Udp);
Service("scim", "Services/Protocol.Scim/Nexid.Protocol.Scim.Api/Nexid.Protocol.Scim.Api.csproj");

Service("directory", "Services/Directory/Nexid.Directory.Api/Nexid.Directory.Api.csproj");
Service("tenant", "Services/Tenant/Nexid.Tenant.Api/Nexid.Tenant.Api.csproj")
    ?.WithEnvironment("Nexid__Bootstrap__Slug", "acme")
    .WithEnvironment("Nexid__Bootstrap__Name", "Acme Corp")
    .WithEnvironment("Nexid__Bootstrap__AdminEmail", "admin@acme.test")
    .WithEnvironment("Nexid__Bootstrap__AdminPassword", adminPassword)
    .WithEnvironment("Nexid__Bootstrap__Plan", "Enterprise");
Service("governance", "Services/Governance/Nexid.Governance.Api/Nexid.Governance.Api.csproj");
Service("audit", "Services/Audit/Nexid.Audit.Api/Nexid.Audit.Api.csproj");
Service("privacy", "Services/Privacy/Nexid.Privacy.Api/Nexid.Privacy.Api.csproj");

// ── Biometrics (src/Services/Auth.Biometric and Bio.*): sign-in, subject registry, one service per modality ──
// They run on the identity building blocks (same database, bus and context tokens), so they join the mesh below.
// Each modality service carries a development template key in its appsettings.Development.json; the ONNX models
// are not shipped (see each service's models/README.md) and a modality without its model reports itself unavailable.
Service("biometric", "Services/Auth.Biometric/Nexid.Auth.Biometric.Api/Nexid.Auth.Biometric.Api.csproj");
Service("bio-subjects", "Services/Bio.Subjects/Nexid.Bio.Subjects.Api/Nexid.Bio.Subjects.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-face", "Services/Bio.Face/Nexid.Bio.Face.Api/Nexid.Bio.Face.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-fingerprint", "Services/Bio.Fingerprint/Nexid.Bio.Fingerprint.Api/Nexid.Bio.Fingerprint.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-iris", "Services/Bio.Iris/Nexid.Bio.Iris.Api/Nexid.Bio.Iris.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-palm-print", "Services/Bio.PalmPrint/Nexid.Bio.PalmPrint.Api/Nexid.Bio.PalmPrint.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-retina", "Services/Bio.Retina/Nexid.Bio.Retina.Api/Nexid.Bio.Retina.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-finger-vein", "Services/Bio.FingerVein/Nexid.Bio.FingerVein.Api/Nexid.Bio.FingerVein.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-palm-vein", "Services/Bio.PalmVein/Nexid.Bio.PalmVein.Api/Nexid.Bio.PalmVein.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-hand-geometry", "Services/Bio.HandGeometry/Nexid.Bio.HandGeometry.Api/Nexid.Bio.HandGeometry.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-ear", "Services/Bio.Ear/Nexid.Bio.Ear.Api/Nexid.Bio.Ear.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);
Service("bio-gait", "Services/Bio.Gait/Nexid.Bio.Gait.Api/Nexid.Bio.Gait.Api.csproj")
    ?.WithEnvironment("Nexid__Biometrics__Api__Authority", publicOrigin);

// Every service can call every other one (internal JSON client); WithReference injects services__<name>__http__0,
// which ServiceClientRegistration.BaseAddress resolves.
foreach (var (name, service) in services)
    foreach (var (other, target) in services)
        if (other != name) service.WithReference(target);

// ── Authorization (src/Services/Authz.*): decision point + one service per access-control model ────────────────
// Same database (own schemas authz_*), same Redis; Nexid's OIDC service is their token issuer.
var authzServices = new Dictionary<string, IResourceBuilder<DotnetProjectResource>>(StringComparer.Ordinal);
if (Deployed(ModuleCatalogDeployment.AuthorizationDecision))
{
    var authzDevelopmentAuthentication = builder.Configuration.GetValue("Nexid:AuthzDevelopmentAuthentication", false);
    string[] authzModels = ["decision", "rbac", "groups", "abac", "rebac"];

    void AuthzService(string model, string relativePath)
    {
        if (!Deployed($"authz-{model}")) return; // a model not in Nexid:Modules
        var service = builder.AddDotnetProject($"authz-{model}", Path.Combine("..", "..", relativePath))
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
            .WithEnvironment("Nexid__Modules", modulesValue)
            .WithEnvironment("Database__Provider", engine.Provider)
            .WithEnvironment("Database__CreateDatabaseIfMissing", "true")
            .WithEnvironment("Database__StartupConnectAttempts", engine.StartupConnectAttempts.ToString())
            .WithEnvironment("Authz__Authentication__Authority", publicOrigin)
            .WithEnvironment("Authz__Authentication__RequireHttpsMetadata", "false")
            .WithEnvironment("Authz__Authentication__DevelopmentMode", authzDevelopmentAuthentication ? "true" : "false")
            .WithReference(database.ConnectionString, connectionName: "Authz")
            .WithReference(redis, connectionName: "Redis")
            .WaitFor(database.Server)
            .WaitFor(redis)
            .WithHttpHealthCheck("/health/ready");
        // appsettings.Development.json pins Services:{model} to localhost ports for `dotnet run`; blank them so the
        // services__authz-{model}__http__0 values injected by WithReference win.
        foreach (var other in authzModels) service.WithEnvironment($"Services__{other}", "");
        authzServices.Add(service.Resource.Name, service);
    }

    AuthzService("rbac", "Services/Authz.Rbac/Nexid.Authz.Rbac.Api/Nexid.Authz.Rbac.Api.csproj");
    AuthzService("groups", "Services/Authz.Groups/Nexid.Authz.Groups.Api/Nexid.Authz.Groups.Api.csproj");
    AuthzService("abac", "Services/Authz.Abac/Nexid.Authz.Abac.Api/Nexid.Authz.Abac.Api.csproj");
    AuthzService("rebac", "Services/Authz.Rebac/Nexid.Authz.Rebac.Api/Nexid.Authz.Rebac.Api.csproj");
    AuthzService("decision", "Services/Authz.Decision/Nexid.Authz.Decision.Api/Nexid.Authz.Decision.Api.csproj");

    // Nexid → authorization: the token endpoint (entitlement claims) and the tenant service (access profile in the console).
    foreach (var bridge in new[] { "oauth", "tenant" })
        if (services.TryGetValue(bridge, out var nexidService)) nexidService.WithReference(authzServices["authz-decision"]);

    // Facts (groups, roles) and engine calls between authorization services.
    foreach (var (name, service) in authzServices)
        foreach (var (other, target) in authzServices)
            if (other != name) service.WithReference(target);
}
else
{
    // Identity only: tokens carry no authz_* claims and the console hides the tenant access profile. Nexid:Modules already
    // turns the bridge off; the explicit setting also covers Nexid:Authorization=false.
    foreach (var bridge in new[] { "oauth", "tenant" })
        if (services.TryGetValue(bridge, out var nexidService)) nexidService.WithEnvironment("Nexid__Authorization__Enabled", "false");
}

// ── Gateway (public entry point, serves the built SPA and proxies /api, /connect, /saml, …) ─────────────────
var gateway = Service("gateway", "Gateway/Nexid.Gateway/Nexid.Gateway.csproj")!
    .WithEndpoint("http", e =>
    {
        e.Port = gatewayPort;   // fixed: public origin, WebAuthn origins and the Angular proxy use it
        e.IsExternal = true;
    })
    .WithUrlForEndpoint("http", u => u.DisplayText = "Nexid (gateway)");
foreach (var (name, service) in services)
    if (name != "gateway") gateway.WithReference(service).WaitFor(service);
foreach (var (_, service) in authzServices)
    gateway.WithReference(service); // routed, but the sign-in experience does not wait for them

// ── Angular dev server (optional) ───────────────────────────────────────────────────────────────────────────
if (builder.Configuration.GetValue("Nexid:WebDevServer", true))
{
    builder.AddJavaScriptApp("web", Path.Combine("..", "..", "..", "web"), "start")
        .WithHttpEndpoint(port: 4200, isProxied: false) // ng serve's default port; proxy.conf.json targets the gateway
        .WithExternalHttpEndpoints()
        .WithReference(gateway)
        .WaitFor(gateway);
}

builder.Build().Run();
