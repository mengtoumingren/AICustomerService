using System.Text.Json;
using System.Reflection;
using System.ComponentModel;
using Frameworks.AgentToolAbstractions;

namespace Agents.Host.Application.Tools;

public class AgentToolDescriptor
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string InputDescription { get; init; } = string.Empty;
    public string PluginName { get; init; } = string.Empty;
    public string FunctionName { get; init; } = string.Empty;
    public AgentToolScope Scope { get; init; } = AgentToolScope.All;
    public string? AppId { get; init; }
    public IReadOnlyList<AgentToolParameterDescriptor> Parameters { get; init; } = Array.Empty<AgentToolParameterDescriptor>();
}

public class AgentToolParameterDescriptor
{
    public string Name { get; init; } = string.Empty;
    public string TypeName { get; init; } = string.Empty;
    public bool IsRequired { get; init; }
    public string Description { get; init; } = string.Empty;
}

public class AgentToolFunctionDescriptor
{
    public string ToolName { get; init; } = string.Empty;
    public string PluginName { get; init; } = string.Empty;
    public string FunctionName { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public AgentToolScope Scope { get; init; } = AgentToolScope.All;
    public string? AppId { get; init; }
    public IReadOnlyList<AgentToolParameterDescriptor> Parameters { get; init; } = Array.Empty<AgentToolParameterDescriptor>();
    public MethodInfo Method { get; init; } = null!;
    public IAgentTool ToolInstance { get; init; } = null!;

    public string ToInputDescription()
    {
        if (Parameters.Count == 0)
        {
            return "Parameters: none.";
        }

        var segments = Parameters.Select(x => $"{x.Name}({x.TypeName}, {(x.IsRequired ? "required" : "optional")})");
        return $"Parameters: {string.Join(", ", segments)}.";
    }
}

public static class AgentToolReflectionHelper
{
    public static string GetPluginName(Type type)
    {
        var name = type.Name.EndsWith("Tool", StringComparison.OrdinalIgnoreCase)
            ? type.Name[..^4]
            : type.Name;

        return string.Concat(name.Select((character, index) =>
            index > 0 && char.IsUpper(character)
                ? $"_{char.ToLowerInvariant(character)}"
                : char.ToLowerInvariant(character).ToString()));
    }

    public static string GetDescriptionOrEmpty(MemberInfo member)
    {
        return member.GetCustomAttribute<DescriptionAttribute>()?.Description?.Trim() ?? string.Empty;
    }

    public static string GetDescriptionOrEmpty(ParameterInfo parameter)
    {
        return parameter.GetCustomAttribute<DescriptionAttribute>()?.Description?.Trim() ?? string.Empty;
    }

    public static string FormatTypeName(Type type)
    {
        var effectiveType = Nullable.GetUnderlyingType(type) ?? type;

        if (effectiveType == typeof(string))
            return "string";
        if (effectiveType == typeof(int))
            return "int";
        if (effectiveType == typeof(long))
            return "long";
        if (effectiveType == typeof(bool))
            return "bool";
        if (effectiveType == typeof(double))
            return "double";
        if (effectiveType == typeof(decimal))
            return "decimal";
        if (effectiveType.IsArray)
            return $"{FormatTypeName(effectiveType.GetElementType()!)}[]";
        if (effectiveType.IsGenericType && effectiveType.GetGenericTypeDefinition() == typeof(List<>))
            return $"{FormatTypeName(effectiveType.GetGenericArguments()[0])}[]";

        return effectiveType.Name;
    }
}
