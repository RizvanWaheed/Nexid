using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.Cqrs;

public sealed class DispatcherTestsCqrs
{
    public sealed record Double(int Value) : IQueryCqrs<int>;

    public sealed class DoubleHandler : IQueryHandlerCqrs<Double, int>
    {
        public Task<int> HandleAsync(Double query, CancellationToken ct) => Task.FromResult(query.Value * 2);
    }

    public sealed record Rename(string Name) : ICommandCqrs<string>;

    public sealed class RenameHandler(List<string> log) : ICommandHandlerCqrs<Rename, string>
    {
        public Task<string> HandleAsync(Rename command, CancellationToken ct)
        {
            log.Add("handler");
            return Task.FromResult(command.Name.Trim());
        }
    }

    public sealed class RenameValidator : IRequestValidatorCqrs<Rename>
    {
        public IEnumerable<ValidationFailureCqrs> Validate(Rename request)
        {
            if (string.IsNullOrWhiteSpace(request.Name)) yield return new ValidationFailureCqrs(nameof(request.Name), "Name is required.");
        }
    }

    public sealed class Tracing<TRequest, TResult>(List<string> log) : IPipelineBehaviorCqrs<TRequest, TResult> where TRequest : IRequestCqrs<TResult>
    {
        public async Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken ct)
        {
            log.Add("before");
            var result = await next();
            log.Add("after");
            return result;
        }
    }

    public sealed record Orphan : ICommandCqrs<UnitCqrs>;

    private static ServiceProvider Build(Action<IServiceCollection>? extra = null)
    {
        var services = new ServiceCollection().AddLogging().AddSingleton(new List<string>());
        services.AddCqrs(typeof(DispatcherTestsCqrs).Assembly);
        extra?.Invoke(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    [Fact]
    public async Task Query_is_routed_to_its_single_handler()
    {
        await using var sp = Build();
        await using var scope = sp.CreateAsyncScope();
        Assert.Equal(42, await scope.ServiceProvider.GetRequiredService<IDispatcherCqrs>().QueryAsync(new Double(21), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Behaviours_wrap_the_handler_in_registration_order()
    {
        await using var sp = Build(s => s.AddScoped(typeof(IPipelineBehaviorCqrs<,>), typeof(Tracing<,>)));
        await using var scope = sp.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IDispatcherCqrs>().SendAsync(new Rename("  Nexid "), TestContext.Current.CancellationToken);
        Assert.Equal("Nexid", result);
        Assert.Equal(new[] { "before", "handler", "after" }, scope.ServiceProvider.GetRequiredService<List<string>>());
    }

    [Fact]
    public async Task Validators_reject_before_the_handler_runs()
    {
        await using var sp = Build();
        await using var scope = sp.CreateAsyncScope();
        var ex = await Assert.ThrowsAsync<DomainValidationExceptionDomain>(() =>
            scope.ServiceProvider.GetRequiredService<IDispatcherCqrs>().SendAsync(new Rename(" "), TestContext.Current.CancellationToken));
        Assert.Contains(nameof(Rename.Name), ex.Errors.Keys);
        Assert.Empty(scope.ServiceProvider.GetRequiredService<List<string>>());
    }

    [Fact]
    public async Task Missing_handler_is_a_clear_error()
    {
        await using var sp = Build();
        await using var scope = sp.CreateAsyncScope();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IDispatcherCqrs>().SendAsync(new Orphan(), TestContext.Current.CancellationToken));
        Assert.Contains(nameof(Orphan), ex.Message);
    }

    [Fact]
    public void Outcome_factories_carry_status_and_payload()
    {
        var problem = OutcomeCqrs.Problem(409, "conflict", "Already exists");
        Assert.Equal(OutcomeKindCqrs.Problem, problem.Kind);
        Assert.Equal(409, problem.StatusCode);
        Assert.Equal("conflict", problem.ProblemCode);
        var created = OutcomeCqrs.Created("/api/x/1", new { id = 1 });
        Assert.Equal(OutcomeKindCqrs.Created, created.Kind);
        Assert.Equal("/api/x/1", created.Location);
        var csv = OutcomeCqrs.Csv(new[] { new { Name = "=cmd" } }, "r.csv");
        Assert.Equal("text/csv", csv.ContentType);
        Assert.Contains("'=cmd", System.Text.Encoding.UTF8.GetString(csv.Bytes!));
    }
}
