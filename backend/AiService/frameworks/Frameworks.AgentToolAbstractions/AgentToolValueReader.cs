using System.Text;
using System.Text.Json;

namespace Frameworks.AgentToolAbstractions;

public static class AgentToolValueReader
{
    public static string GetRequiredString(IReadOnlyDictionary<string, JsonElement> parameters, string key)
    {
        if (!parameters.TryGetValue(key, out var value))
        {
            throw new InvalidOperationException($"Missing required parameter '{key}'.");
        }

        var text = GetString(value);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException($"Parameter '{key}' must be a non-empty string.");
        }

        return text;
    }

    public static string? GetOptionalString(IReadOnlyDictionary<string, JsonElement> parameters, string key)
    {
        return parameters.TryGetValue(key, out var value) ? GetString(value) : null;
    }

    public static int GetOptionalInt(IReadOnlyDictionary<string, JsonElement> parameters, string key, int defaultValue)
    {
        if (!parameters.TryGetValue(key, out var value))
        {
            return defaultValue;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt32(out var number) => number,
            JsonValueKind.String when int.TryParse(value.GetString(), out var parsed) => parsed,
            _ => defaultValue
        };
    }

    public static Dictionary<string, string> GetStringDictionary(IReadOnlyDictionary<string, JsonElement> parameters, string key)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!parameters.TryGetValue(key, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        foreach (var property in value.EnumerateObject())
        {
            result[property.Name] = GetString(property.Value) ?? string.Empty;
        }

        return result;
    }

    public static List<string> GetStringList(IReadOnlyDictionary<string, JsonElement> parameters, string key)
    {
        var result = new List<string>();
        if (!parameters.TryGetValue(key, out var value))
        {
            return result;
        }

        if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                var text = GetString(item);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result.Add(text.Trim());
                }
            }
        }

        return result;
    }

    public static HttpContent? GetOptionalContent(IReadOnlyDictionary<string, JsonElement> parameters)
    {
        if (!parameters.TryGetValue("body", out var value))
        {
            return null;
        }

        var contentType = GetOptionalString(parameters, "contentType");
        if (value.ValueKind == JsonValueKind.String)
        {
            return new StringContent(value.GetString() ?? string.Empty, Encoding.UTF8, contentType ?? "text/plain");
        }

        var json = value.GetRawText();
        return new StringContent(json, Encoding.UTF8, contentType ?? "application/json");
    }

    private static string? GetString(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            JsonValueKind.Null => null,
            _ => value.GetRawText()
        };
    }
}
