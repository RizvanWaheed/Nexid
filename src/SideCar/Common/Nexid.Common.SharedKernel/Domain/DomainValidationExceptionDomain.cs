namespace Nexid.Common.SharedKernel;

[WireName("DomainValidationException")]
public sealed class DomainValidationExceptionDomain(string message, IDictionary<string, string[]>? errors = null)
    : NexidExceptionDomain(message, 400, "validation_failed")
{
    public IDictionary<string, string[]> Errors { get; } = errors ?? new Dictionary<string, string[]>();
}
