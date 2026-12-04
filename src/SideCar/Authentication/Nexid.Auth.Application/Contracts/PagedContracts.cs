namespace Nexid.Auth.Contracts;

public sealed record PagedContracts<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
