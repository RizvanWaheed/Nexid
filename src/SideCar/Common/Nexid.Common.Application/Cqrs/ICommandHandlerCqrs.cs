namespace Nexid.Common.Cqrs;

public interface ICommandHandlerCqrs<in TCommand, TResult> where TCommand : ICommandCqrs<TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct);
}
