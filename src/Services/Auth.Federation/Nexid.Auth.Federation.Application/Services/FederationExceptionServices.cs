using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Federation.Application.Services;

/// <summary>Federation outcome that is reported back to the login page as ?error={code}.</summary>
public sealed class FederationExceptionServices(string code) : NexidExceptionDomain(code, 400, code);
