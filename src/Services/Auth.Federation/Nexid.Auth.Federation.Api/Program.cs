using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Federation.Application.EventHandlers;
using Nexid.Auth.Federation.Application.Services;
using Nexid.Auth.Federation.Infrastructure.Persistence;
using Nexid.Auth.Federation.Infrastructure.Services;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Federation);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<FederationDbContextPersistence>(builder.Configuration, FederationDbContextPersistence.SchemaName);
services.AddScoped<IFederationDbContextAbstractions>(sp => sp.GetRequiredService<FederationDbContextPersistence>());
services.AddServiceDataProtection<FederationDbContextPersistence>(ServiceNames.Federation);
services.AddHttpClient(ExternalAuthService.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(15)).AddStandardResilienceHandler();
services.AddScoped<ExternalAuthService>();
services.AddScoped<ChallengeStateProtectorServices>();
services.AddScoped<FederatedAccountService>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<FederationDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
