using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Nexid.Auth;
using Nexid.Auth.Hosting;
using Nexid.Common.Deployment;
using Nexid.Gateway.Context;
using Nexid.Gateway.Routing;
using Nexid.Gateway.Security;

var builder = WebApplication.CreateBuilder(args);
builder.AddNexidCore(ServiceNames.Gateway);

var services = builder.Services;
var modules = DeployedModulesDeployment.From(builder.Configuration);
services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
services.AddProblemDetails();
services.AddHealthChecks();
services.Configure<ForwardedHeadersOptions>(o =>
{
    // TLS terminates at NGINX (Keepalived VIP) on a private network you control.
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
    o.ForwardLimit = 1;
});

services.AddScoped<SessionResolverContext>();
services.AddScoped<TenantResolverContext>();
services.AddSingleton<ContextTokenFactoryContext>();
services.AddGatewayRateLimiting();
services.AddReverseProxy()
    .LoadFromMemory(ServiceRoutesRouting.BuildRoutes(modules), ServiceRoutesRouting.BuildClusters(builder.Configuration, modules))
    .AddTransforms(ContextTokenTransformContext.Apply);

var app = builder.Build();
app.UseForwardedHeaders();
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseMiddleware<SecurityHeadersMiddlewareSecurity>();
app.UseMiddleware<InternalPathGuardMiddlewareSecurity>();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseMiddleware<CsrfMiddlewareSecurity>();
app.UseMiddleware<GatewayContextMiddlewareContext>();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapReverseProxy();

// What this installation runs (Nexid:Modules), for the console and the sign-in pages. Public: no secret in it.
app.MapGet("/api/platform/modules", (DeployedModulesDeployment deployed) => Results.Ok(new
{
    everything = deployed.Everything,
    modules = ModuleCatalogDeployment.All.Select(m => new
    {
        name = m.Name,
        kind = m.Kind.ToString(),
        title = m.Title,
        core = m.IsCore,
        deployed = deployed.IsDeployed(m.Name),
        requires = m.Requires,
    }),
}));
foreach (var route in ServiceRoutesRouting.NotDeployed(modules))
{
    var module = route.Service;
    app.Map(route.Path, () => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: $"The {module} module is not deployed.",
            detail: $"This installation does not run {module} (Nexid:Modules).", extensions: new Dictionary<string, object?> { ["code"] = "module_not_deployed", ["module"] = module }))
        .WithOrder(1000);
}
app.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found."));
app.MapFallbackToFile("index.html"); // Angular SPA (wwwroot) with client-side routing
await app.RunAsync();
