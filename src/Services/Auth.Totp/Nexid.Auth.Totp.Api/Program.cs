using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Auth.Totp.Application.Abstractions;
using Nexid.Auth.Totp.Application.EventHandlers;
using Nexid.Auth.Totp.Application.Services;
using Nexid.Auth.Totp.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Totp);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<TotpDbContextPersistence>(builder.Configuration, TotpDbContextPersistence.SchemaName);
services.AddScoped<ITotpDbContextAbstractions>(sp => sp.GetRequiredService<TotpDbContextPersistence>());
services.AddServiceDataProtection<TotpDbContextPersistence>(ServiceNames.Totp);
services.AddScoped<TotpService>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<MfaResetRequestedHandlerEventHandlers, MfaResetRequestedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<TotpDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
