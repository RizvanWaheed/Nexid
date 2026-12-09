using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Privacy.Application.EventHandlers;
using Nexid.Privacy.Application.Services;
using Nexid.Privacy.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Privacy);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<PrivacyDbContextPersistence>(builder.Configuration, PrivacyDbContextPersistence.SchemaName);
services.AddScoped<IPrivacyDbContextAbstractions>(sp => sp.GetRequiredService<PrivacyDbContextPersistence>());
services.AddScoped<PersonalDataExporterServices>();
services.AddScoped<DsarService>();
services.AddScoped<ConsentService>();
services.AddHttpContextAccessor();
services.AddScoped<Nexid.Privacy.Application.Abstractions.IClientContextAbstractions, Nexid.Privacy.Api.Adapters.HttpClientContextAdapters>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<PrivacyDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
