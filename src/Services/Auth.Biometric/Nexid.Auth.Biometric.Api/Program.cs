using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Nexid.Auth;
using Nexid.Auth.Biometric.Api;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Application.EventHandlers;
using Nexid.Auth.Biometric.Application.Services;
using Nexid.Auth.Biometric.Infrastructure.Clients;
using Nexid.Auth.Biometric.Infrastructure.Persistence;
using Nexid.Auth.Clients;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Biometric);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<BiometricAuthDbContextPersistence>(builder.Configuration, BiometricAuthDbContextPersistence.SchemaName);
services.AddScoped<IBiometricAuthDbContextAbstractions>(sp => sp.GetRequiredService<BiometricAuthDbContextPersistence>());
services.AddModalityClients(builder.Configuration);
services.AddScoped<LoginPolicyService>();
services.AddScoped<BiometricFactorService>();
services.Configure<KestrelServerOptions>(o => o.Limits.MaxRequestBodySize = BiometricFormReader.MaxRequestBytes);
services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = BiometricFormReader.MaxRequestBytes);

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<BiometricEnrolledHandlerEventHandlers, BiometricEnrolledEvents>();
services.AddEventHandler<BiometricRemovedHandlerEventHandlers, BiometricRemovedEvents>();
services.AddEventHandler<BiometricSubjectDeletedHandlerEventHandlers, BiometricSubjectDeletedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();
services.AddEventHandler<BiometricSignedInHandlerEventHandlers, BiometricSignedInEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<BiometricAuthDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
