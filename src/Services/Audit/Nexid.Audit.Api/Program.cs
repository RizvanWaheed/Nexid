using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Application.EventHandlers;
using Nexid.Audit.Application.Options;
using Nexid.Audit.Application.Services;
using Nexid.Audit.Infrastructure.Persistence;
using Nexid.Audit.Infrastructure.Workers;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Audit);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.Configure<RetentionOptions>(builder.Configuration.GetSection(RetentionOptions.Section));
services.AddServiceDatabase<AuditDbContextPersistence>(builder.Configuration, AuditDbContextPersistence.SchemaName);
services.AddScoped<IAuditDbContextAbstractions>(sp => sp.GetRequiredService<AuditDbContextPersistence>());
services.AddServiceDataProtection<AuditDbContextPersistence>(ServiceNames.Audit); // webhook secrets, shared by replicas
services.AddScoped<AuditWriterServices>();
services.AddScoped<AuditVerifierServices>();
services.AddHttpClient(WebhookDispatcherWorkers.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false }); // no redirects into internal networks
services.AddHostedService<WebhookDispatcherWorkers>();
services.AddHostedService<AuditMaintenanceWorker>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<AuditRecordedHandlerEventHandlers, AuditRecordedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<AuditDbContextPersistence>(AuditSchemaHardeningPersistence.Statements);
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
