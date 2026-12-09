using Nexid.Auth;
using Nexid.Auth.Authorization;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.EventHandlers;
using Nexid.Tenant.Application.Options;
using Nexid.Tenant.Application.Services;
using Nexid.Tenant.Infrastructure.Adapters;
using Nexid.Tenant.Infrastructure.Persistence;
using Nexid.Tenant.Infrastructure.Workers;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

// The source of truth for tenants resolves them from its own database (registered before the HTTP default).
services.AddScoped<LocalTenantDirectoryServices>();
services.AddScoped<ITenantDirectoryTenancy>(sp => sp.GetRequiredService<LocalTenantDirectoryServices>());
builder.AddNexidServiceDefaults(ServiceNames.Tenant);
builder.Services.AddCqrs(typeof(Program).Assembly);

services.Configure<BootstrapOptions>(builder.Configuration.GetSection(BootstrapOptions.Section));
services.AddServiceDatabase<TenantDbContextPersistence>(builder.Configuration, TenantDbContextPersistence.SchemaName);
services.AddScoped<ITenantDbContextAbstractions>(sp => sp.GetRequiredService<TenantDbContextPersistence>());
services.AddScoped<LicenseService>();
services.AddScoped<TenantProvisioningService>();
services.AddScoped<MutationContextCommon>();
// Home-realm discovery: e-mail domains routed to identity providers, proven with DNS TXT records.
services.Configure<DomainRoutingOptions>(builder.Configuration.GetSection(DomainRoutingOptions.Section));
services.AddScoped<DomainRouteService>();
services.AddSingleton<IDomainVerifierAbstractions, DnsDomainVerifierAdapters>();
services.AddHostedService<TenantBootstrapWorker>();
// The organisation's access-control profile lives in the authorization services (src/Services/Authz.*).
services.AddAuthorizationPlatform(builder.Configuration);
services.AddScoped<IAuthorizationProfilesAbstractions, AuthorizationProfilesAdapters>();
services.AddEventHandler<LocalTenantCacheInvalidationHandlerEventHandlers, TenantChangedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<TenantDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
