using Microsoft.AspNetCore.Authentication.Negotiate;
using Nexid.Auth.Kerberos.Api.Endpoints;
using Nexid.Auth.Kerberos.Application.Abstractions;
using Nexid.Auth.Kerberos.Application.Services;
using Nexid.Auth.Kerberos.Infrastructure.Persistence;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Kerberos);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<KerberosDbContextPersistence>(builder.Configuration, KerberosDbContextPersistence.SchemaName);
services.AddScoped<IKerberosDbContextAbstractions>(sp => sp.GetRequiredService<KerberosDbContextPersistence>());
services.AddScoped<KerberosSignInService>();
services.AddScoped<RealmAdminService>();

// SPNEGO via GSSAPI (MIT krb5). The keytab with HTTP/<public host>@REALM is supplied through KRB5_KTNAME.
// Kerberos only: NTLM needs connection affinity through the proxy chain and is rejected by KerberosPrincipal.Parse.
services.AddAuthentication().AddNegotiate(KerberosEndpointSupportCommon.Scheme, o => o.PersistKerberosCredentials = false);
services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<KerberosDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
