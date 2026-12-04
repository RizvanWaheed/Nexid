using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Protocol.Scim.Api.Endpoints;
using Nexid.Protocol.Scim.Application.Abstractions;
using Nexid.Protocol.Scim.Application.Services;
using Nexid.Protocol.Scim.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Scim);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<ScimDbContextPersistence>(builder.Configuration, ScimDbContextPersistence.SchemaName);
services.AddScoped<IScimDbContextAbstractions>(sp => sp.GetRequiredService<ScimDbContextPersistence>());
services.AddScoped<ScimClientService>();
services.AddScoped<ScimResourceService>();
services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<ScimDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
