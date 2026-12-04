using System.Data.Common;
using Microsoft.EntityFrameworkCore.Storage;

namespace Nexid.Common.Persistence.Providers;

/// <summary>Retry strategy for providers without a built-in one (Oracle, MySQL): retries exceptions the ADO.NET driver marks transient.</summary>
public sealed class NexidRetryingExecutionStrategyProviders(ExecutionStrategyDependencies dependencies, int maxRetryCount, TimeSpan maxRetryDelay)
    : ExecutionStrategy(dependencies, maxRetryCount, maxRetryDelay)
{
    protected override bool ShouldRetryOn(Exception exception) =>
        exception is DbException { IsTransient: true } or TimeoutException
        || exception.InnerException is DbException { IsTransient: true } or TimeoutException;
}
