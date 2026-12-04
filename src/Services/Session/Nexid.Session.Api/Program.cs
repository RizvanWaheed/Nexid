using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Session.Api.Adapters;
using Nexid.Session.Application.Abstractions;
using Nexid.Session.Application.EventHandlers;
using Nexid.Session.Application.Services;
using Nexid.Session.Infrastructure.Persistence;
using Nexid.Session.Infrastructure.Workers;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Session);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<SessionDbContextPersistence>(builder.Configuration, SessionDbContextPersistence.SchemaName);
services.AddScoped<ISessionDbContextAbstractions>(sp => sp.GetRequiredService<SessionDbContextPersistence>());
services.AddScoped<SessionManagerServices>();
services.AddScoped<SignInOrchestratorServices>();
services.AddScoped<ISessionCookieAbstractions, SessionCookieAdapters>();
services.AddScoped<IClientContextAbstractions, HttpClientContextAdapters>();
services.AddHostedService<SessionCleanupWorker>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserStatusChangedHandlerEventHandlers, UserStatusChangedEvents>();
services.AddEventHandler<PasswordChangedHandlerEventHandlers, PasswordChangedEvents>();
services.AddEventHandler<MfaResetRequestedHandlerEventHandlers, MfaResetRequestedEvents>();
services.AddEventHandler<UserAdminRoleChangedHandlerEventHandlers, UserAdminRoleChangedEvents>();
services.AddEventHandler<SessionsRevocationRequestedHandlerEventHandlers, SessionsRevocationRequestedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();
services.AddEventHandler<FactorEnrolledHandlerEventHandlers, FactorEnrolledEvents>();
services.AddEventHandler<FactorRemovedHandlerEventHandlers, FactorRemovedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<SessionDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
