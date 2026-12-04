using Nexid.AppRegistry.Api.Endpoints;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Services;
using Nexid.AppRegistry.Infrastructure.Adapters;
using Nexid.AppRegistry.Infrastructure.Persistence;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Http;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.AppRegistry);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<AppRegistryDbContextPersistence>(builder.Configuration, AppRegistryDbContextPersistence.SchemaName);
services.AddScoped<IAppRegistryDbContextAbstractions>(sp => sp.GetRequiredService<AppRegistryDbContextPersistence>());
services.AddServiceClient<OAuthRegistrarAdapters>(builder.Configuration, ServiceNames.OAuth);
services.AddTransient<IOAuthRegistrarAbstractions>(sp => sp.GetRequiredService<OAuthRegistrarAdapters>());
services.AddScoped<ApplicationCatalogServices>();
services.AddScoped<PolicyDecisionPointServices>();
services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<AppRegistryDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
