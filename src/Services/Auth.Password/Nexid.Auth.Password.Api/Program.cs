using Microsoft.AspNetCore.Identity;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Auth.Email;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Auth.Password.Application.Abstractions;
using Nexid.Auth.Password.Application.EventHandlers;
using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Password.Domain;
using Nexid.Auth.Password.Infrastructure.Persistence;
using Nexid.Auth.Password.Infrastructure.Services;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Password);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<PasswordDbContextPersistence>(builder.Configuration, PasswordDbContextPersistence.SchemaName);
services.AddScoped<IPasswordDbContextAbstractions>(sp => sp.GetRequiredService<PasswordDbContextPersistence>());
services.AddNexidEmail(builder.Configuration);
services.AddSingleton<IPasswordHasher<PasswordCredential>, PasswordHasher<PasswordCredential>>();
services.AddHttpClient<HibpClientServices>(c =>
    {
        c.BaseAddress = new Uri("https://api.pwnedpasswords.com/");
services.AddTransient<IHibpClientAbstractions>(sp => sp.GetRequiredService<HibpClientServices>());
        c.Timeout = TimeSpan.FromSeconds(5);
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Nexid-Identity/1.0");
    })
    .AddStandardResilienceHandler();
services.AddScoped<PasswordPolicyValidatorServices>();
services.AddScoped<PasswordService>();
services.AddScoped<VerificationTokenService>();
services.AddScoped<PasswordEmailService>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<PasswordDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
