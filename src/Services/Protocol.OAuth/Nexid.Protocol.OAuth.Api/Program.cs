using Nexid.Auth;
using Nexid.Auth.Authorization;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Protocol.OAuth.Api.Endpoints;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.EventHandlers;
using Nexid.Protocol.OAuth.Application.Options;
using Nexid.Protocol.OAuth.Application.Services;
using Nexid.Protocol.OAuth.Infrastructure.Adapters;
using Nexid.Protocol.OAuth.Infrastructure.Persistence;
using Nexid.Protocol.OAuth.Infrastructure.Workers;
using Nexid.Protocols.OpenIddict;
using Nexid.Protocols.OpenIddict.Authorization;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.OAuth);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<OAuthDbContextPersistence>(builder.Configuration, NexidScopes.StoreSchema);
services.AddScoped<IOAuthDbContextAbstractions>(sp => sp.GetRequiredService<OAuthDbContextPersistence>());
services.AddScoped<IClientRegistrationStoreAbstractions, OpenIddictClientStoreAdapters>();
services.AddScoped<ITokenRevokerAbstractions, OpenIddictTokenRevokerAdapters>();
services.AddScoped<OAuthClientService>();
services.AddOptions<ResourceCatalogOptions>().Bind(builder.Configuration.GetSection(ResourceCatalogOptions.Section));
services.AddScoped<ApiResourceService>();
services.AddScoped<ProtectedResourceMetadataService>();
services.AddOptions<TokenExchangeOptions>().Bind(builder.Configuration.GetSection(TokenExchangeOptions.Section));
services.AddScoped<TokenExchangeService>();
services.AddOptions<ClientRegistrationOptions>().Bind(builder.Configuration.GetSection(ClientRegistrationOptions.Section))
    .Validate(o => o.MaxRegistrationsPerHour >= 1 && o.MetadataDocumentMaxBytes is >= 512 and <= 65536, "Nexid:OAuth:Registration limits are out of range.")
    .Validate(o => !o.AllowPrivateNetworks || builder.Environment.IsDevelopment(), "Nexid:OAuth:Registration:AllowPrivateNetworks is for development only.")
    .ValidateOnStart();
services.AddMemoryCache();
services.AddSingleton<IClientMetadataFetcherAbstractions, ClientMetadataFetcherAdapters>();
services.AddScoped<ClientRegistrationService>();
services.AddHostedService<SelfRegisteredClientExpiryWorker>();
services.AddOptions<CibaOptions>().Bind(builder.Configuration.GetSection(CibaOptions.Section))
    .Validate(o => o.Interval is >= 1 and <= 60 && o.MaxPendingPerUser >= 1 && o.MaxExpiry >= TimeSpan.FromSeconds(30), "Nexid:OAuth:Ciba limits are out of range.")
    .Validate(o => !o.AllowHttpLoopbackNotifications || builder.Environment.IsDevelopment(), "Nexid:OAuth:Ciba:AllowHttpLoopbackNotifications is for development only.")
    .ValidateOnStart();
services.AddHttpClient(CibaNotifierAdapters.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false });
services.AddScoped<ICibaNotifierAbstractions, CibaNotifierAdapters>();
services.AddSingleton<IIdTokenHintValidatorAbstractions, IdTokenHintValidatorAdapters>();
services.AddScoped<CibaService>();
services.AddHostedService<CibaExpiryWorker>();
services.AddHostedService<ResourceGrantSyncWorker>();
services.AddScoped<GrantEvaluatorServices>();
services.AddHostedService<TokenPruningWorker>();
services.AddControllers();
builder.AddNexidAuthorizationServer<OAuthDbContextPersistence>();
services.AddAuthorizationPlatform(builder.Configuration);
services.AddScoped<TokenEntitlementsAuthorization>(); // authz_* claims per the tenant's access profile

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserStatusChangedHandlerEventHandlers, UserStatusChangedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();
services.AddEventHandler<ApplicationDeletedHandlerEventHandlers, ApplicationDeletedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<OAuthDbContextPersistence>();
await AuthorizationScopes.EnsureAsync(app.Services); // authz.* scopes → audience nexid-authz
app.UseNexidServiceDefaults();
app.MapControllers();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
