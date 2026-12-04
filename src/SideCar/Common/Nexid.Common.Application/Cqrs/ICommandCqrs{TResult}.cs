namespace Nexid.Common.Cqrs;

/// <summary>
/// A request that changes state. Exactly one <see cref="ICommandHandlerCqrs{TCommand,TResult}"/> handles it, against the
/// primary (read-write) database.
/// </summary>
public interface ICommandCqrs<TResult> : IRequestCqrs<TResult>;
