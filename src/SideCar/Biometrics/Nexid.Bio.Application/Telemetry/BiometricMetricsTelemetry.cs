using System.Diagnostics;
using System.Diagnostics.Metrics;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Telemetry;

/// <summary>Meter <c>Nexid.Biometrics</c>: operations and their duration by kind, modality and outcome.</summary>
public sealed class BiometricMetricsTelemetry
{
    public const string MeterName = "Nexid.Biometrics";

    private readonly Counter<long> _operations;
    private readonly Histogram<double> _duration;

    public BiometricMetricsTelemetry(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _operations = meter.CreateCounter<long>("nexid.biometrics.operations", "{operation}", "Biometric operations by kind, modality and outcome.");
        _duration = meter.CreateHistogram<double>("nexid.biometrics.operation.duration", "s", "End-to-end duration of biometric operations.");
    }

    public void Record(BiometricOperationKindDomain kind, BiometricModalityDomain modality, string outcome, TimeSpan elapsed)
    {
        var tags = new TagList { { "kind", kind.ToString() }, { "modality", modality.ToString() }, { "outcome", outcome } };
        _operations.Add(1, tags);
        _duration.Record(elapsed.TotalSeconds, tags);
    }
}
