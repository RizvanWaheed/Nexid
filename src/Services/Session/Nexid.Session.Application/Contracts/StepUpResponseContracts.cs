namespace Nexid.Session.Application.Contracts;

public sealed record StepUpResponseContracts(string PendingToken, IReadOnlyList<string> Methods, bool AlreadySatisfied);
