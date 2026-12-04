using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Nexid.Common.Cqrs;

public static class CqrsServiceCollectionExtensionsCqrs
{
    private static readonly Type[] HandlerContracts = [typeof(ICommandHandlerCqrs<,>), typeof(IQueryHandlerCqrs<,>)];

    /// <summary>
    /// Registers the dispatcher, the default behaviours (logging/tracing, validation) and every handler and validator
    /// found in <paramref name="entryAssembly"/> and the Nexid assemblies it references (transitively), so a service's
    /// Api, Infrastructure and Application layers are all scanned. Two handlers for one request fail at start-up.
    /// </summary>
    public static IServiceCollection AddCqrs(this IServiceCollection services, Assembly entryAssembly)
    {
        services.TryAddScoped<IDispatcherCqrs, DispatcherCqrs>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehaviorCqrs<,>), typeof(LoggingBehaviorCqrs<,>)));
        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehaviorCqrs<,>), typeof(ValidationBehaviorCqrs<,>)));

        foreach (var assembly in NexidAssemblies(entryAssembly))
            foreach (var type in LoadableTypes(assembly).Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }))
                foreach (var contract in type.GetInterfaces().Where(i => i.IsGenericType))
                {
                    var definition = contract.GetGenericTypeDefinition();
                    if (HandlerContracts.Contains(definition))
                    {
                        var existing = services.FirstOrDefault(d => d.ServiceType == contract);
                        if (existing is not null && existing.ImplementationType != type)
                            throw new InvalidOperationException(
                                $"{contract.GenericTypeArguments[0].FullName} has two handlers: {existing.ImplementationType?.FullName} and {type.FullName}.");
                        services.TryAddScoped(contract, type);
                    }
                    else if (definition == typeof(IRequestValidatorCqrs<>))
                    {
                        services.TryAddEnumerable(ServiceDescriptor.Scoped(contract, type));
                    }
                }
        return services;
    }

    /// <summary>The entry assembly and every referenced assembly whose name starts with "Nexid.".</summary>
    internal static IReadOnlyList<Assembly> NexidAssemblies(Assembly entryAssembly)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal) { entryAssembly.GetName().Name! };
        var result = new List<Assembly> { entryAssembly };
        var queue = new Queue<Assembly>(result);
        while (queue.TryDequeue(out var current))
        {
            foreach (var reference in current.GetReferencedAssemblies())
            {
                if (reference.Name is not { } name || !name.StartsWith("Nexid.", StringComparison.Ordinal) || !seen.Add(name)) continue;
                var loaded = Assembly.Load(reference);
                result.Add(loaded);
                queue.Enqueue(loaded);
            }
        }
        return result;
    }

    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }
}
