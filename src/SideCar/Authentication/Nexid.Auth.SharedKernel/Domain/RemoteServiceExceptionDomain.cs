using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>A downstream microservice returned an error; status and code are propagated to the caller.</summary>
[WireName("RemoteServiceException")]
public sealed class RemoteServiceExceptionDomain(string service, int statusCode, string code, string message)
    : NexidExceptionDomain(message, statusCode, code)
{
    public string Service { get; } = service;
}
