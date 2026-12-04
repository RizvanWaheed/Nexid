using System.Reflection;

namespace Nexid.Common.SharedKernel;

/// <summary>
/// Pins the name a type has outside the process (integration-event type names in the outbox, OpenAPI schema ids).
/// Only needed where the default rule of <see cref="WireNames"/> does not give the published name.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Interface, Inherited = false)]
public sealed class WireNameAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}

/// <summary>
/// External names of types. C# types are named <c>&lt;Name&gt;&lt;Folder&gt;</c> (e.g. <c>UserRegisteredEvents</c> in
/// <c>Messaging/Events</c>); the published name stays <c>&lt;Name&gt;</c> so stored events, queues and API clients are not
/// affected by the naming convention: <see cref="WireNameAttribute"/> if present, otherwise the type name without the last
/// namespace segment when it ends with it.
/// </summary>
public static class WireNames
{
    public static string Of(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (type.GetCustomAttribute<WireNameAttribute>(inherit: false) is { } pinned)
            return pinned.Name;

        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        if (tick >= 0) name = name[..tick];

        var ns = type.Namespace;
        if (string.IsNullOrEmpty(ns)) return name;
        var segment = ns[(ns.LastIndexOf('.') + 1)..];
        return name.Length > segment.Length && name.EndsWith(segment, StringComparison.Ordinal) ? name[..^segment.Length] : name;
    }
}
