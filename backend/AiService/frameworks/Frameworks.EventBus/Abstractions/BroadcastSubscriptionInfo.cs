using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Frameworks.EventBus.Abstractions;

public class BroadcastSubscriptionInfo
{
    public Dictionary<string, Type> EventTypes { get; } = [];

    public JsonSerializerOptions JsonSerializerOptions { get; } = new(EventBusSubscriptionInfo.DefaultSerializerOptions);
}
