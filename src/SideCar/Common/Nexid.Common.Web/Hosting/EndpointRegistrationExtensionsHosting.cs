using System.Reflection;
using Microsoft.AspNetCore.Routing;

namespace Nexid.Common.Hosting;

public static class EndpointRegistrationExtensionsHosting
{
    /// <summary>
    /// Maps every non-abstract <see cref="IEndpointHosting"/> in <paramref name="assembly"/>. Types are mapped in ordinal order of
    /// their full names. The order only affects how endpoints are listed, because ASP.NET Core chooses a route by its
    /// template precedence, not by registration order.
    /// </summary>
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(assembly);

        var endpoints = assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false } && typeof(IEndpointHosting).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal);

        foreach (var type in endpoints)
        {
            var endpoint = (IEndpointHosting)(Activator.CreateInstance(type)
                ?? throw new InvalidOperationException($"Endpoint {type.FullName} needs a public parameterless constructor."));
            endpoint.MapEndpoint(app);
        }
        return app;
    }
}
