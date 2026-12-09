using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Auth.Email;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Otp.Api.Adapters;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.EventHandlers;
using Nexid.Auth.Otp.Infrastructure.Hosting;
using Nexid.Auth.Otp.Infrastructure.Persistence;
using Nexid.Auth.Persistence;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Otp);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<OtpDbContextPersistence>(builder.Configuration, OtpDbContextPersistence.SchemaName);
services.AddScoped<IOtpDbContextAbstractions>(sp => sp.GetRequiredService<OtpDbContextPersistence>());
services.AddServiceDataProtection<OtpDbContextPersistence>(ServiceNames.Otp);
services.AddNexidEmail(builder.Configuration);
services.AddHttpContextAccessor();
services.AddScoped<IClientContextAbstractions, HttpClientContextAdapters>();
services.AddOtpServices(builder.Configuration, builder.Environment.IsProduction());

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();
services.AddEventHandler<MfaResetRequestedHandlerEventHandlers, MfaResetRequestedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<OtpDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
