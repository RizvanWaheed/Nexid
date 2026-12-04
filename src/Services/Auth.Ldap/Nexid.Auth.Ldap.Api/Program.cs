using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Ldap.Application.Services;
using Nexid.Auth.Ldap.Infrastructure.Persistence;
using Nexid.Auth.Ldap.Infrastructure.Services;
using Nexid.Auth.Ldap.Infrastructure.Workers;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Ldap);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<LdapDbContextPersistence>(builder.Configuration, LdapDbContextPersistence.SchemaName);
services.AddScoped<ILdapDbContextAbstractions>(sp => sp.GetRequiredService<LdapDbContextPersistence>());
services.AddServiceDataProtection<LdapDbContextPersistence>(ServiceNames.Ldap);
services.AddScoped<LdapDirectoryClientServices>();
services.AddScoped<ILdapDirectoryClientAbstractions>(sp => sp.GetRequiredService<LdapDirectoryClientServices>());
services.AddScoped<LdapAuthenticationService>();
services.AddScoped<LdapSyncService>();
services.AddHostedService<LdapSyncWorker>();
services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<LdapDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
