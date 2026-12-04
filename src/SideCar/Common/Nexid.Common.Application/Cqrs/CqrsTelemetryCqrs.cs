using System.Diagnostics;

namespace Nexid.Common.Cqrs;

/// <summary>ActivitySource for command/query spans. Add "Nexid.Cqrs" to the OpenTelemetry tracer sources to export them.</summary>
public static class CqrsTelemetryCqrs
{
    public const string SourceName = "Nexid.Cqrs";

    public static readonly ActivitySource Source = new(SourceName);
}
