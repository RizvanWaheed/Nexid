using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Hosting;
using Nexid.Bio.Domain;
using Nexid.Bio.Persistence;
using Nexid.Bio.Security;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

namespace Nexid.Bio.Hosting;

public static class BiometricServiceExtensionsHosting
{
    /// <summary>
    /// A modality microservice (<c>bio-{slug}</c>): Nexid service defaults (context tokens, tenancy, problem details, health,
    /// telemetry), the biometric API scheme, CQRS, persistence and event bus, the pipeline and the engine chosen by
    /// <paramref name="engine"/>.
    /// </summary>
    public static WebApplicationBuilder AddNexidBiometricModality(this WebApplicationBuilder builder, BiometricModalityDomain modality, Action<BiometricEngineBuilderHosting> engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        var route = ModalityRoutesDomain.For(modality);
        builder.AddNexidServiceDefaults(route.ServiceName);
        builder.Services.AddBiometricApiAuthentication(builder.Configuration);
        builder.Services.AddCqrs(typeof(BiometricServiceExtensionsHosting).Assembly);
        builder.Services.AddBiometricModalityInfrastructure(builder.Configuration, route);
        builder.Services.Configure<KestrelServerOptions>(o => o.Limits.MaxRequestBodySize = ApiLimitsHosting.MaxRequestBytes);
        builder.Services.Configure<FormOptions>(o =>
        {
            o.MultipartBodyLengthLimit = ApiLimitsHosting.MaxRequestBytes;
            o.ValueCountLimit = ApiLimitsHosting.MaxFiles + 16;
        });
        engine(new BiometricEngineBuilderHosting(builder, route));
        return builder;
    }

    /// <summary>Middleware, database initialisation and every biometric endpoint (API, admin, internal).</summary>
    public static async Task<WebApplication> UseNexidBiometricModalityAsync(this WebApplication app)
    {
        await app.Services.InitializeDatabaseAsync<BiometricDbContextPersistence>();
        app.UseNexidServiceDefaults();
        app.MapEndpoints(typeof(BiometricServiceExtensionsHosting).Assembly);
        return app;
    }
}
