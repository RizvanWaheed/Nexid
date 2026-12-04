using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Protocol.LdapServer.Api.Endpoints;
using Nexid.Protocol.LdapServer.Application.Abstractions;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Application.EventHandlers;
using Nexid.Protocol.LdapServer.Application.Services;
using Nexid.Protocol.LdapServer.Domain;
using Nexid.Protocol.LdapServer.Infrastructure.Hosting;
using Nexid.Protocol.LdapServer.Infrastructure.Persistence;
using Nexid.Protocol.LdapServer.Infrastructure.Security;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.LdapServer);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
var ldap = builder.Configuration.GetSection(LdapServerOptionsHosting.Section).Get<LdapServerOptionsHosting>() ?? new LdapServerOptionsHosting();
services.Configure<LdapServerOptionsHosting>(builder.Configuration.GetSection(LdapServerOptionsHosting.Section));
var tlsAvailable = !string.IsNullOrEmpty(ldap.CertificatePath);
if (!tlsAvailable && ldap.RequireSecureBind && !builder.Environment.IsDevelopment())
    throw new InvalidOperationException($"{LdapServerOptionsHosting.Section}:CertificatePath is required while RequireSecureBind is on.");
services.AddSingleton(new LdapDit(DistinguishedName.Parse(ldap.Suffix)));
services.AddSingleton(new LdapServerSettingsContracts(ldap.RequireSecureBind, ldap.MaxSizeLimit, ldap.CacheSeconds, tlsAvailable, ldap.PublicHost,
    ldap.Port is null ? null : ldap.PublicPort, tlsAvailable && ldap.TlsPort is not null ? ldap.PublicTlsPort : null));

services.AddServiceDatabase<LdapServerDbContextPersistence>(builder.Configuration, LdapServerDbContextPersistence.SchemaName);
services.AddScoped<ILdapServerDbContextAbstractions>(sp => sp.GetRequiredService<LdapServerDbContextPersistence>());
services.AddSingleton<ISecretHasherAbstractions, Pbkdf2SecretHasherSecurity>();
services.AddMemoryCache();
services.AddScoped<LdapTreeCacheServices>();
services.AddScoped<LdapBindHandlerServices>();
services.AddScoped<LdapSearchHandlerServices>();
services.AddSingleton<LdapExtendedHandlerServices>();
services.AddScoped<LdapApplicationAdminService>();
services.AddHostedService<LdapListenerHosting>();
services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<ApplicationDeletedHandlerEventHandlers, ApplicationDeletedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<LdapServerDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
