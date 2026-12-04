namespace Nexid.Auth.Messaging;

/// <summary>Event types this service consumes (populated by AddEventHandler).</summary>
public sealed class EventSubscriptionsMessaging
{
    private readonly HashSet<string> _types = new(StringComparer.Ordinal);
    public IReadOnlyCollection<string> Types => _types;
    public void Add(Type eventType) => _types.Add(EventTypeRegistryMessaging.NameOf(eventType));
}
