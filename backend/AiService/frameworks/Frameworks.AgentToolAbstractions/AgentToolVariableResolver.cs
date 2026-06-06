using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Frameworks.AgentToolAbstractions;

public static partial class AgentToolVariableResolver
{
    [GeneratedRegex("\\$\\(([^)]+)\\)", RegexOptions.Compiled)]
    private static partial Regex VariablePattern();

    public static string ReplaceString(string? value, IReadOnlyDictionary<string, string>? variables)
    {
        if (string.IsNullOrEmpty(value) || variables == null || variables.Count == 0)
        {
            return value ?? string.Empty;
        }

        return VariablePattern().Replace(value, match =>
        {
            var variableName = match.Groups[1].Value.Trim();
            return variables.TryGetValue(variableName, out var resolvedValue)
                ? resolvedValue
                : match.Value;
        });
    }

    public static JsonElement? ReplaceJsonElement(JsonElement? value, IReadOnlyDictionary<string, string>? variables)
    {
        if (!value.HasValue)
        {
            return null;
        }

        if (value.Value.ValueKind == JsonValueKind.Undefined)
        {
            return value;
        }

        if (variables == null || variables.Count == 0)
        {
            return value.Value.Clone();
        }

        var node = ReplaceNode(value.Value, variables);
        return CreateJsonElement(node);
    }

    private static JsonNode? ReplaceNode(JsonElement value, IReadOnlyDictionary<string, string> variables)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Object => ReplaceObject(value, variables),
            JsonValueKind.Array => ReplaceArray(value, variables),
            JsonValueKind.String => JsonValue.Create(ReplaceString(value.GetString(), variables)),
            JsonValueKind.Null => null,
            _ => JsonNode.Parse(value.GetRawText())
        };
    }

    private static JsonObject ReplaceObject(JsonElement value, IReadOnlyDictionary<string, string> variables)
    {
        var result = new JsonObject();
        foreach (var property in value.EnumerateObject())
        {
            result[ReplaceString(property.Name, variables)] = ReplaceNode(property.Value, variables);
        }

        return result;
    }

    private static JsonArray ReplaceArray(JsonElement value, IReadOnlyDictionary<string, string> variables)
    {
        var result = new JsonArray();
        foreach (var item in value.EnumerateArray())
        {
            result.Add(ReplaceNode(item, variables));
        }

        return result;
    }

    private static JsonElement CreateJsonElement(JsonNode? node)
    {
        var json = node?.ToJsonString() ?? "null";
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
