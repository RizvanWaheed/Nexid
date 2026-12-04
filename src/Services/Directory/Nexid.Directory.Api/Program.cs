using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Directory.Application.Abstractions;
using Nexid.Directory.Application.EventHandlers;
using Nexid.Directory.Application.Services;
using Nexid.Directory.Infrastructure.Persistence;
using Nexid.Directory.Infrastructure.Workers;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Directory);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<DirectoryDbContextPersistence>(builder.Configuration, DirectoryDbContextPersistence.SchemaName);
services.AddScoped<IDirectoryDbContextAbstractions>(sp => sp.GetRequiredService<DirectoryDbContextPersistence>());
services.AddScoped<LicenseGuardServices>();
services.AddScoped<UserService>();
services.AddScoped<EntitlementService>();
services.AddScoped<DirectorySyncService>();
services.AddScoped<DirectoryViewService>();
services.AddScoped<ProvisioningService>();
services.AddHostedService<EntitlementExpiryWorker>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserSignedInHandlerEventHandlers, UserSignedInEvents>();
services.AddEventHandler<UserErasureRequestedHandlerEventHandlers, UserErasureRequestedEvents>();
services.AddEventHandler<ApplicationChangedHandlerEventHandlers, ApplicationChangedEvents>();
services.AddEventHandler<ApplicationDeletedHandlerEventHandlers, ApplicationDeletedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<DirectoryDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
