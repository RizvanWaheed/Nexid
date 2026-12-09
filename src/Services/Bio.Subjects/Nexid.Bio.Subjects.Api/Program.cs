using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Bio.Security;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.EventHandlers;
using Nexid.Bio.Subjects.Application.Services;
using Nexid.Bio.Subjects.Infrastructure.Persistence;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.BioSubjects);
builder.Services.AddCqrs(typeof(Program).Assembly);
builder.Services.AddBiometricApiAuthentication(builder.Configuration);

var services = builder.Services;
services.AddServiceDatabase<SubjectsDbContextPersistence>(builder.Configuration, SubjectsDbContextPersistence.SchemaName);
services.AddScoped<ISubjectsDbContextAbstractions>(sp => sp.GetRequiredService<SubjectsDbContextPersistence>());
services.AddScoped<SubjectLifecycleService>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();
services.AddEventHandler<MfaResetRequestedHandlerEventHandlers, MfaResetRequestedEvents>();
services.AddEventHandler<UserStatusChangedHandlerEventHandlers, UserStatusChangedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<SubjectsDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
