using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Protocol.Saml.Api.Adapters;
using Nexid.Protocol.Saml.Api.Endpoints;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.EventHandlers;
using Nexid.Protocol.Saml.Application.Services;
using Nexid.Protocol.Saml.Infrastructure.Adapters;
using Nexid.Protocol.Saml.Infrastructure.Persistence;
using Nexid.Protocol.Saml.Infrastructure.Workers;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidServiceDefaults(ServiceNames.Saml);
builder.Services.AddCqrs(typeof(Program).Assembly);

var services = builder.Services;
services.AddServiceDatabase<SamlDbContextPersistence>(builder.Configuration, SamlDbContextPersistence.SchemaName);
services.AddScoped<ISamlDbContextAbstractions>(sp => sp.GetRequiredService<SamlDbContextPersistence>());
services.AddSingleton<ISamlCodecAbstractions, SamlCodecAdapters>();
services.AddSingleton<ICertificateFactoryAbstractions, CertificateFactoryAdapters>();
services.AddHttpClient(MetadataFetcherAdapters.ClientName, c => c.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
services.AddTransient<IMetadataFetcherAbstractions, MetadataFetcherAdapters>();
services.AddScoped<SigningKeyService>();
services.AddScoped<SamlSsoInteractorServices>();
services.AddScoped<SamlLogoutInteractorServices>();
services.AddScoped<SamlAccountResolverServices>();
services.AddScoped<SamlFederationInteractorServices>();
services.AddScoped<SamlMetadataService>();
services.AddScoped<ServiceProviderAdminService>();
services.AddScoped<IdentityProviderAdminService>();
services.AddSingleton<SamlMessageProtectorAdapters>();
services.AddHostedService<SamlHousekeepingWorker>();

services.AddEventHandler<TenantCacheInvalidationHandlerClients, TenantChangedEvents>();
services.AddEventHandler<UserErasedHandlerEventHandlers, UserErasedEvents>();
services.AddEventHandler<ApplicationDeletedHandlerEventHandlers, ApplicationDeletedEvents>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync<SamlDbContextPersistence>();
app.UseNexidServiceDefaults();
app.MapEndpoints(typeof(Program).Assembly);
await app.RunAsync();
