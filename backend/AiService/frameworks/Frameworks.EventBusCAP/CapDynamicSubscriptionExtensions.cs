using System.Diagnostics.CodeAnalysis;
using DotNetCore.CAP;
using Frameworks.EventBus.Abstractions;
using Frameworks.EventBus.Events;
using Frameworks.EventBusCAP;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection;

public static class CapDynamicSubscriptionExtensions
{
    /// <summary>
    /// Registers a point-to-point event handler with a dynamically generated CAP subscriber.
    /// The generated <see cref="ICapSubscribe"/> wrapper is equivalent to:
    /// <code>
    /// [CapSubscribe("event.p2p.{EventTypeName}")]
    /// Task HandleAsync(TEvent @event) => handler.Handle(@event);
    /// </code>
    /// </summary>
    public static IEventBusBuilder AddDynamicP2pSubscription<TEvent, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(
        this IEventBusBuilder builder)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        var eventType = typeof(TEvent);
        var handlerType = typeof(THandler);
        var routingKey = $"event.p2p.{eventType.Name}";

        var wrapperType = DynamicCapSubscriberGenerator.GetOrCreateWrapperType(
            handlerType, eventType, routingKey);

        RegisterServices(builder, eventType, handlerType, wrapperType);
        builder.Services.Configure<EventBusSubscriptionInfo>(o =>
        {
            o.EventTypes[eventType.Name] = eventType;
        });

        return builder;
    }

    /// <summary>
    /// Registers a broadcast event handler with a dynamically generated CAP subscriber.
    /// The generated wrapper uses a per-instance consumer group so ALL instances
    /// receive the event (not competing consumers).
    /// <code>
    /// [CapSubscribe("event.broadcast.{EventTypeName}", Group = "{instanceGroup}")]
    /// Task HandleAsync(TEvent @event) => handler.Handle(@event);
    /// </code>
    /// </summary>
    public static IEventBusBuilder AddDynamicBroadcastSubscription<TEvent, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(
        this IEventBusBuilder builder)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        var eventType = typeof(TEvent);
        var handlerType = typeof(THandler);
        var routingKey = $"event.broadcast.{eventType.Name}";

        // Unique group per instance → each instance gets its own queue,
        // guaranteeing true broadcast delivery.
        var wrapperType = DynamicCapSubscriberGenerator.GetOrCreateWrapperType(
            handlerType, eventType, routingKey, DynamicCapSubscriberGenerator.BroadcastGroup);

        RegisterServices(builder, eventType, handlerType, wrapperType);
        builder.Services.Configure<BroadcastSubscriptionInfo>(o =>
        {
            o.EventTypes[eventType.Name] = eventType;
        });

        return builder;
    }

    private static void RegisterServices(
        IEventBusBuilder builder,
        Type eventType,
        Type handlerType,
        Type wrapperType)
    {
        // Keyed registration for multiple-handler-per-event support.
        // ServiceDescriptor ctor: (serviceType, serviceKey, implementationType, lifetime)
        builder.Services.Add(new ServiceDescriptor(
            typeof(IIntegrationEventHandler),
            eventType,
            handlerType,
            ServiceLifetime.Transient));

        // Non-keyed registration for the dynamic wrapper's constructor injection
        var handlerInterfaceType = typeof(IIntegrationEventHandler<>).MakeGenericType(eventType);
        builder.Services.AddTransient(handlerInterfaceType, sp =>
            sp.GetRequiredKeyedService<IIntegrationEventHandler>(eventType));

        // Register the dynamic wrapper as ICapSubscribe
        builder.Services.AddTransient(typeof(ICapSubscribe), wrapperType);
    }
}
