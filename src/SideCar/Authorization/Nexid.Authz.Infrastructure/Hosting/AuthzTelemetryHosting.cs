using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Nexid.Common.Cqrs;

namespace Nexid.Authz.Hosting;

/// <summary>
/// OpenTelemetry for the gateway and every service (the "service defaults" of an Aspire solution, kept in SideCar
/// so the Clean Architecture reference rules stay unchanged): logs, metrics and traces, exported over OTLP when
/// <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> is set. The Aspire AppHost sets it to the dashboard; in Compose or Swarm point it at
/// an OpenTelemetry Collector, or leave it unset to export nothing.
/// </summary>
public static class AuthzTelemetryHosting
{
    public static WebApplicationBuilder AddAuthzTelemetry(this WebApplicationBuilder builder, string serviceName)
    {
        var configuration = builder.Configuration;
        builder.Logging.AddOpenTelemetry(o =>
        {
            o.IncludeFormattedMessage = true;
            o.IncludeScopes = true;
        });

        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(r => r
                .AddService(serviceName: configuration["OTEL_SERVICE_NAME"] ?? ServiceNames.Host(serviceName), serviceNamespace: "nexid")
                .AddAttributes([new KeyValuePair<string, object>("deployment.environment.name", builder.Environment.EnvironmentName)]))
            .WithMetrics(m => m
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddMeter("System.Runtime", "Microsoft.AspNetCore.Server.Kestrel", "Microsoft.EntityFrameworkCore", "Npgsql", Diagnostics.AuthzActivityDiagnostics.SourceName))
            .WithTracing(t =>
            {
                t.AddSource(builder.Environment.ApplicationName, "Npgsql", CqrsTelemetryCqrs.SourceName, Diagnostics.AuthzActivityDiagnostics.SourceName)
                    .AddAspNetCoreInstrumentation(o => o.Filter = Traced)
                    .AddHttpClientInstrumentation();
                if (builder.Environment.IsDevelopment()) t.SetSampler(new AlwaysOnSampler());
            });

        if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"])) otel.UseOtlpExporter();
        return builder;
    }

    // Health probes run every few seconds and would drown the traces.
    private static bool Traced(HttpContext http) =>
        !http.Request.Path.StartsWithSegments("/health") && !http.Request.Path.StartsWithSegments("/openapi");
}
