namespace Nexid.Common.Cqrs;

public sealed record ValidationFailureCqrs(string Field, string Message);
