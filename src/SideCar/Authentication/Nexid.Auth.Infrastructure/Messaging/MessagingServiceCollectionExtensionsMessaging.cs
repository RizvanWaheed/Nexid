using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nexid.Auth.Persistence;

namespace Nexid.Auth.Messaging;

public static class MessagingServiceCollectionExtensionsMessaging
{
    public static IServiceCollection AddEventBus<TContext>(this IServiceCollection services) where TContext : ServiceDbContextPersistence
    {
        services.TryAddSingleton<EventSubscriptionsMessaging>();
        services.AddScoped<IEventPublisherMessaging, EventPublisherMessaging<TContext>>();
        services.AddHostedService<EventConsumerWorkerMessaging<TContext>>();
        return services;
    }

    public static IServiceCollection AddEventHandler<THandler, TEvent>(this IServiceCollection services)
        where THandler : EventHandlerMessaging<TEvent>
        where TEvent : IntegrationEventMessaging
    {
        services.TryAddSingleton<EventSubscriptionsMessaging>();
        services.AddScoped<IEventHandlerMessaging, THandler>();
        var subscriptions = (EventSubscriptionsMessaging?)services.First(d => d.ServiceType == typeof(EventSubscriptionsMessaging)).ImplementationInstance;
        if (subscriptions is null)
        {
            subscriptions = new EventSubscriptionsMessaging();
            services.Replace(ServiceDescriptor.Singleton(subscriptions));
        }
        subscriptions.Add(typeof(TEvent));
        return services;
    }
}
