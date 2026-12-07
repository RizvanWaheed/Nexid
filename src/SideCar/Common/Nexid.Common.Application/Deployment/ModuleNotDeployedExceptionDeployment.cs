namespace Nexid.Common.Deployment;

/// <summary>
/// A call to a module that this installation does not run. Derives from <see cref="HttpRequestException"/> (status 503),
/// so every caller that already treats an unreachable service as unavailable handles it the same way, without the
/// timeouts and retries of a real network failure.
/// </summary>
public sealed class ModuleNotDeployedExceptionDeployment(string module)
    : HttpRequestException($"The {module} module is not deployed (Nexid:Modules).", null, System.Net.HttpStatusCode.ServiceUnavailable)
{
    public string Module { get; } = module;
}
