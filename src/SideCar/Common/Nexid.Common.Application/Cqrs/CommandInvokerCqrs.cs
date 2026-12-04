using Microsoft.Extensions.DependencyInjection;

namespace Nexid.Common.Cqrs;

internal sealed class CommandInvokerCqrs<TCommand, TResult> : HandlerInvokerCqrs<TResult> where TCommand : ICommandCqrs<TResult>
{
    public override Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct)
    {
        var command = (TCommand)request;
        var handler = services.GetService<ICommandHandlerCqrs<TCommand, TResult>>()
            ?? throw new InvalidOperationException($"No command handler is registered for {typeof(TCommand).FullName}.");
        return PipelineCqrs.Run(command, services, () => handler.HandleAsync(command, ct), ct);
    }
}
