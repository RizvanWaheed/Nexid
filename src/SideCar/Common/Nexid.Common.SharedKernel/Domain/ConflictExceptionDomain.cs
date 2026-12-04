namespace Nexid.Common.SharedKernel;

[WireName("ConflictException")]
/// <summary>The request conflicts with the current state (409); <paramref name="code"/> refines the machine-readable reason.</summary>
public sealed class ConflictExceptionDomain(string message, string code = "conflict") : NexidExceptionDomain(message, 409, code);
