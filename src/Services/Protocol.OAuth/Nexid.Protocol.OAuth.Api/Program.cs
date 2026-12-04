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
