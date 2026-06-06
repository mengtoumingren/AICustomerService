using System.Collections.Concurrent;
using System.Reflection;
using System.Reflection.Emit;
using DotNetCore.CAP;
using Frameworks.EventBus.Abstractions;
using Frameworks.EventBus.Events;

namespace Frameworks.EventBusCAP;

public static class DynamicCapSubscriberGenerator
{
    private static readonly AssemblyBuilder AssemblyBuilder;
    private static readonly ModuleBuilder ModuleBuilder;

    private static readonly ConcurrentDictionary<string, Lazy<Type>> TypeCache = new();

    // ── Broadcast instance grouping ──────────────────────────────────────
    // Each process instance gets a unique group so broadcast events are
    // delivered to ALL instances (not competing consumers).
    // Override from application startup for a stable identity across restarts.
    private static string _broadcastGroup = Guid.NewGuid().ToString("N");

    /// <summary>
    /// The dynamic assembly that holds all generated subscriber types.
    /// </summary>
    public static Assembly Assembly => AssemblyBuilder;

    /// <summary>
    /// Unique group name for broadcast subscribers in this process instance.
    /// All broadcast <see cref="ICapSubscribe"/> wrappers use this value as
    /// their <c>[CapSubscribe(…, Group = …)]</c> so that CAP creates a
    /// separate queue per instance — guaranteeing every instance receives
    /// every broadcast event.
    /// </summary>
    public static string BroadcastGroup => _broadcastGroup;

    /// <summary>
    /// Override the broadcast group with a stable identity (e.g. a container
    /// hostname, pod name, or deployment-specific id). When not set, a random
    /// GUID is used — correct but creates orphaned queues on restart.
    /// </summary>
    public static void SetBroadcastGroup(string group)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(group);
        _broadcastGroup = group;
    }

    static DynamicCapSubscriberGenerator()
    {
        var assemblyName = new AssemblyName("Frameworks.EventBusCAP.DynamicSubscribers");
        AssemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            assemblyName, AssemblyBuilderAccess.Run);
        ModuleBuilder = AssemblyBuilder.DefineDynamicModule("MainModule");
    }

    /// <summary>
    /// Generates (or retrieves) an <see cref="ICapSubscribe"/> wrapper type for the given handler and event.
    /// <para>
    /// P2P — generated equivalent:
    /// <code>
    /// [CapSubscribe("event.p2p.{EventName}")]
    /// Task HandleAsync(TEvent @event) =&gt; handler.Handle(@event);
    /// </code>
    /// </para>
    /// <para>
    /// Broadcast (group != null) — generated equivalent:
    /// <code>
    /// [CapSubscribe("event.broadcast.{EventName}", Group = "{group}")]
    /// Task HandleAsync(TEvent @event) =&gt; handler.Handle(@event);
    /// </code>
    /// </para>
    /// </summary>
    /// <param name="group">
    /// Optional CAP consumer group. For broadcast subscriptions, pass
    /// <see cref="BroadcastGroup"/> to ensure per-instance queues.
    /// Pass <c>null</c> for P2P subscriptions.
    /// </param>
    public static Type GetOrCreateWrapperType(Type handlerType, Type eventType, string routingKey, string? group = null)
    {
        var typeName = $"{handlerType.Name}_DynamicSubscriber_{(group ?? "p2p")}";

        return TypeCache.GetOrAdd(typeName, _ => new Lazy<Type>(() =>
            EmitWrapperType(typeName, handlerType, eventType, routingKey, group))).Value;
    }

    private static Type EmitWrapperType(string typeName, Type handlerType, Type eventType, string routingKey, string? group)
    {
        var typeBuilder = ModuleBuilder.DefineType(
            typeName,
            TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Sealed,
            typeof(object),
            [typeof(ICapSubscribe)]);

        var handlerInterfaceType = typeof(IIntegrationEventHandler<>).MakeGenericType(eventType);

        // Field: private readonly IIntegrationEventHandler<TEvent> _handler
        var handlerField = typeBuilder.DefineField(
            "_handler",
            handlerInterfaceType,
            FieldAttributes.Private | FieldAttributes.InitOnly);

        // Constructor(handler)
        EmitConstructor(typeBuilder, handlerInterfaceType, handlerField);

        // HandleAsync(TEvent @event) with [CapSubscribe]
        EmitHandleMethod(typeBuilder, eventType, handlerInterfaceType, handlerField, routingKey, group);

        return typeBuilder.CreateTypeInfo()!.AsType();
    }

    private static void EmitConstructor(
        TypeBuilder typeBuilder,
        Type handlerInterfaceType,
        FieldBuilder handlerField)
    {
        var ctor = typeBuilder.DefineConstructor(
            MethodAttributes.Public,
            CallingConventions.Standard,
            [handlerInterfaceType]);

        var il = ctor.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, typeof(object).GetConstructor(Type.EmptyTypes)!);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Stfld, handlerField);
        il.Emit(OpCodes.Ret);
    }

    private static void EmitHandleMethod(
        TypeBuilder typeBuilder,
        Type eventType,
        Type handlerInterfaceType,
        FieldBuilder handlerField,
        string routingKey,
        string? group)
    {
        var method = typeBuilder.DefineMethod(
            "HandleAsync",
            MethodAttributes.Public | MethodAttributes.Virtual,
            typeof(Task),
            [eventType]);

        // CAP 8.x CapSubscribeAttribute only has .ctor(string name, bool isPartial)
        var attrCtor = typeof(CapSubscribeAttribute).GetConstructor([typeof(string), typeof(bool)])
            ?? throw new InvalidOperationException("CapSubscribeAttribute.ctor(string, bool) not found.");

        if (group != null)
        {
            var groupProp = typeof(CapSubscribeAttribute).GetProperty("Group")
                ?? throw new InvalidOperationException("CapSubscribeAttribute.Group property not found.");
            method.SetCustomAttribute(new CustomAttributeBuilder(
                attrCtor,             // .ctor(string name, bool isPartial)
                [routingKey, false],  // ctor args
                [groupProp],          // named properties
                [group]));            // named property values
        }
        else
        {
            method.SetCustomAttribute(new CustomAttributeBuilder(attrCtor, [routingKey, false]));
        }

        // body: return _handler.Handle(@event)
        var il = method.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld, handlerField);
        il.Emit(OpCodes.Ldarg_1);

        var handleMethod = handlerInterfaceType.GetMethod("Handle", [eventType])!;
        il.Emit(OpCodes.Callvirt, handleMethod);
        il.Emit(OpCodes.Ret);
    }
}
