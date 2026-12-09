using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Keys;

/// <summary>Re-encrypts a batch of the tenant's templates with the active key; repeat until <c>remaining</c> is 0.</summary>
public sealed record RewrapCommandKeys(int BatchSize, string Actor) : ICommandCqrs<RewrapResultContracts>;
