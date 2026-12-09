using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Protocol.Oidc.Api.Handlers;
using Nexid.Protocol.Oidc.Application.Services;
using Nexid.Protocol.Oidc.Infrastructure.Persistence;
using Nexid.Protocols.OpenIddict;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Oidc);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<OidcStoreDbContextPersistence>(builder.Configuration, NexidScopes.StoreSchema);
services.AddScoped<AuthorizeInteractorServices>();
services.AddScoped<UserInfoInteractorServices>();
services.AddControllers();
builder.AddNexidAuthorizationServer<OidcStoreDbContextPersistence>();
// Client ID metadata documents: clients named by an https URL are registered from it on first use (OAuth service).
services.AddOpenIddict().AddServer(o => o.AddEventHandler(MetadataDocumentClientHandlers.Descriptor));
services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();

var app = builder.Build();
await app.Services.WaitForTokenStoreAsync();
app.UseNexidServiceDefaults();
app.MapControllers();
await app.RunAsync();
