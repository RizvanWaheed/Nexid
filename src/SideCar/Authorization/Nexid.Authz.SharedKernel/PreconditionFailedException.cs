using Nexid.Common.SharedKernel;

namespace Nexid.Authz.SharedKernel;

/// <summary>A precondition of a write (expected revision, tuple must/must not exist) was not met (412).</summary>
public sealed class PreconditionFailedException(string message) : NexidExceptionDomain(message, 412, "precondition_failed");
