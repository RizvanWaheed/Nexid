using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Auth.Passkey.Application.Abstractions;
using Nexid.Auth.Passkey.Application.EventHandlers;
using Nexid.Auth.Passkey.Application.Options;
using Nexid.Auth.Passkey.Application.Services;
using Nexid.Auth.Passkey.Infrastructure.Persistence;
using Nexid.Auth.Passkey.Infrastructure.Services;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Passkey);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<PasskeyDbContextPersistence>(builder.Configuration, PasskeyDbContextPersistence.SchemaName);
services.AddScoped<IPasskeyDbContextAbstractions>(sp => sp.GetRequiredService<PasskeyDbContextPersistence>());
var webauthn = builder.Configuration.GetSection(WebAuthnSettingsOptions.Section).Get<WebAuthnSettingsOptions>() ?? new WebAuthnSettingsOptions();
services.AddFido2(o =>
{
    o.RPID = webauthn.RelyingPartyId;
    o.RPName = webauthn.RelyingPartyName;
    o.Origins = webauthn.Origins.ToHashSet(StringComparer.OrdinalIgnoreCase);
    o.TimestampDriftTolerance = 300_000;
});
services.AddScoped<WebAuthnService>();
services.AddScoped<PasskeyCredentialService>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<MfaResetRequestedHandlerEventHandlers, MfaResetRequestedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<PasskeyDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
