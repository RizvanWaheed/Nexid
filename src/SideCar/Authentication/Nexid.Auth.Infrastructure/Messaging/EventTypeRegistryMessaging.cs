using System.Text.Json;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Messaging;

/// <summary>
/// Integration-event type names on the bus. Names are <see cref="WireNames"/> (<c>UserRegistered</c>, not the C# name
/// <c>UserRegisteredEvents</c>), so events already in the outbox or in consumer offsets stay readable across renames.
/// </summary>
public static class EventTypeRegistryMessaging
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, Type> Types = typeof(IntegrationEventMessaging).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && typeof(IntegrationEventMessaging).IsAssignableFrom(t))
        .ToDictionary(WireNames.Of, StringComparer.Ordinal);

    public static string NameOf(Type type) => WireNames.Of(type);

    public static Type? Resolve(string name) => Types.GetValueOrDefault(name);

    public static IntegrationEventMessaging? Deserialize(string name, string payload) =>
        Resolve(name) is { } type ? (IntegrationEventMessaging?)JsonSerializer.Deserialize(payload, type, Json) : null;
}
