using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Nexid.Authz.Diagnostics;

/// <summary>Spans and metrics of authorization work (checks per engine, cache hits, decision latency).</summary>
public static class AuthzActivityDiagnostics
{
    public const string SourceName = "Nexid.Authz";

    public static readonly ActivitySource Source = new(SourceName);
    public static readonly Meter Meter = new(SourceName);

    /// <summary>authz.checks{engine, effect}: evaluations performed by an engine or the decision point.</summary>
    public static readonly Counter<long> Checks = Meter.CreateCounter<long>("authz.checks", description: "Authorization evaluations");

    /// <summary>authz.check.duration{engine}: evaluation time in milliseconds.</summary>
    public static readonly Histogram<double> CheckDuration = Meter.CreateHistogram<double>("authz.check.duration", "ms", "Evaluation time");

    /// <summary>authz.cache{engine, result=hit|miss}.</summary>
    public static readonly Counter<long> Cache = Meter.CreateCounter<long>("authz.cache", description: "Decision cache lookups");

    public static void RecordCheck(string engine, string effect, double milliseconds)
    {
        Checks.Add(1, new KeyValuePair<string, object?>("engine", engine), new KeyValuePair<string, object?>("effect", effect));
        CheckDuration.Record(milliseconds, new KeyValuePair<string, object?>("engine", engine));
    }
}
