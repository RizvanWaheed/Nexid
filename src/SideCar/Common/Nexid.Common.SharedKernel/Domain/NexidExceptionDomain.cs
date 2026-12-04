namespace Nexid.Common.SharedKernel;

[WireName("NexidException")]
public abstract class NexidExceptionDomain(string message, int statusCode, string code) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}
