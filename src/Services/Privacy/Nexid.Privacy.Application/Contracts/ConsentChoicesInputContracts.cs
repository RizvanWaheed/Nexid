using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Contracts;

/// <param name="Source"><c>sign-in</c> (the prompt after signing in) or <c>account</c>.</param>
public sealed record ConsentChoicesInputContracts(IReadOnlyList<ConsentChoiceContracts> Choices, string? Source);
