using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Governance.Application.Abstractions;
using Nexid.Governance.Application.EventHandlers;
using Nexid.Governance.Application.Services;
using Nexid.Governance.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Governance);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<GovernanceDbContextPersistence>(builder.Configuration, GovernanceDbContextPersistence.SchemaName);
services.AddScoped<IGovernanceDbContextAbstractions>(sp => sp.GetRequiredService<GovernanceDbContextPersistence>());
services.AddScoped<AccessRequestService>();
services.AddScoped<AccessReviewService>();
services.AddScoped<ComplianceReportService>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserStatusChangedHandlerEventHandlers, UserStatusChangedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<GovernanceDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
