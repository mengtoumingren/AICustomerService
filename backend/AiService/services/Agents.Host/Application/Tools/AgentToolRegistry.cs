using System.Text.Json;
using System.Reflection;
using Frameworks.AgentToolAbstractions;
using Microsoft.SemanticKernel;

namespace Agents.Host.Application.Tools;

public class AgentToolRegistry
{
    private readonly IReadOnlyDictionary<string, AgentToolFunctionDescriptor> _functions;
    private readonly IReadOnlyCollection<AgentToolDescriptor> _descriptors;
    private readonly AgentToolContextAccessor _contextAccessor;

    public AgentToolRegistry(IEnumerable<IAgentTool> tools, AgentToolContextAccessor contextAccessor, IToolHostService? toolHostService = null)
    {
        _contextAccessor = contextAccessor;

        // Track tools with their appId (null = system-wide, string = custom tool for that app)
        var allToolEntries = new List<(IAgentTool Tool, string? AppId)>();

        foreach (var tool in tools)
        {
            allToolEntries.Add((tool, null));
        }

        // Custom tools from ToolHostService — each belongs to a specific app
        if (toolHostService != null)
        {
            foreach (var (appId, appTools) in toolHostService.GetToolsGroupedByAppId())
            {
                foreach (var tool in appTools)
                {
                    allToolEntries.Add((tool, appId));
                }
            }
        }

        var functions = new Dictionary<string, AgentToolFunctionDescriptor>(StringComparer.OrdinalIgnoreCase);
        var descriptors = new List<AgentToolDescriptor>();

        foreach (var (tool, appId) in allToolEntries)
        {
            var toolScope = tool is IAgentToolScope scopedTool ? scopedTool.Scope : AgentToolScope.All;

            var reflectedFunctions = GetFunctionDescriptors(tool, toolScope, appId);
            if (reflectedFunctions.Count == 0)
            {
                if (!functions.TryAdd(tool.Name, new AgentToolFunctionDescriptor
                {
                    ToolName = tool.Name,
                    PluginName = AgentToolReflectionHelper.GetPluginName(tool.GetType()),
                    FunctionName = tool.Name,
                    Description = tool.Description,
                    Scope = toolScope,
                    AppId = appId,
                    Parameters = Array.Empty<AgentToolParameterDescriptor>(),
                    Method = tool.GetType().GetMethod(nameof(IAgentTool.ExecuteAsync))!,
                    ToolInstance = tool
                }))
                {
                    throw new InvalidOperationException($"Duplicate tool name '{tool.Name}' detected.");
                }

                descriptors.Add(new AgentToolDescriptor
                {
                    Name = tool.Name,
                    Description = tool.Description,
                    InputDescription = tool.InputDescription,
                    PluginName = AgentToolReflectionHelper.GetPluginName(tool.GetType()),
                    FunctionName = tool.Name,
                    AppId = appId,
                    Parameters = Array.Empty<AgentToolParameterDescriptor>()
                });

                continue;
            }

            foreach (var function in reflectedFunctions)
            {
                if (!functions.TryAdd(function.FunctionName, function))
                {
                    throw new InvalidOperationException($"Duplicate tool function name '{function.FunctionName}' detected.");
                }

                descriptors.Add(new AgentToolDescriptor
                {
                    Name = function.ToolName,
                    Description = function.Description,
                    InputDescription = function.ToInputDescription(),
                    PluginName = function.PluginName,
                    FunctionName = function.FunctionName,
                    Scope = function.Scope,
                    AppId = function.AppId,
                    Parameters = function.Parameters
                });
            }
        }

        _functions = functions;
        _descriptors = descriptors;
    }

    public IReadOnlyCollection<AgentToolDescriptor> GetTools()
    {
        return _descriptors;
    }

    public IReadOnlyCollection<AgentToolFunctionDescriptor> GetFunctions()
    {
        return _functions.Values.ToArray();
    }

    public IReadOnlyCollection<AgentToolFunctionDescriptor> GetFunctions(AgentToolScope scope)
    {
        return _functions.Values
            .Where(f => (f.Scope & scope) != AgentToolScope.None)
            .ToArray();
    }

    public IReadOnlyCollection<AgentToolFunctionDescriptor> GetFunctions(AgentToolScope scope, string? appId)
    {
        return _functions.Values
            .Where(f => (f.Scope & scope) != AgentToolScope.None)
            .Where(f => f.AppId == null || f.AppId == appId)
            .ToArray();
    }

    public async Task<AgentToolExecutionResult> ExecuteAsync(string toolName, AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        if (!_functions.TryGetValue(toolName, out var function))
        {
            return AgentToolExecutionResult.Fail($"Tool '{toolName}' not found.");
        }

        if (function.Method.Name == nameof(IAgentTool.ExecuteAsync))
        {
            return await function.ToolInstance.ExecuteAsync(context, parameters, cancellationToken);
        }

        var previousContext = _contextAccessor.Current;
        _contextAccessor.Current = context;

        try
        {
            var args = BuildInvocationArguments(function, parameters, cancellationToken);
            var invocationResult = function.Method.Invoke(function.ToolInstance, args);
            return await UnwrapInvocationResultAsync(toolName, invocationResult);
        }
        catch (TargetInvocationException exception) when (exception.InnerException != null)
        {
            return AgentToolExecutionResult.Fail(exception.InnerException.Message);
        }
        catch (Exception exception)
        {
            return AgentToolExecutionResult.Fail(exception.Message);
        }
        finally
        {
            _contextAccessor.Current = previousContext;
        }
    }

    private static List<AgentToolFunctionDescriptor> GetFunctionDescriptors(IAgentTool tool, AgentToolScope scope, string? appId = null)
    {
        var pluginName = AgentToolReflectionHelper.GetPluginName(tool.GetType());

        return tool.GetType()
            .GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Where(x => x.GetCustomAttribute<KernelFunctionAttribute>() != null)
            .Select(method =>
            {
                var functionName = method.GetCustomAttribute<KernelFunctionAttribute>()?.Name;
                if (string.IsNullOrWhiteSpace(functionName))
                {
                    functionName = method.Name;
                }

                var parameters = method.GetParameters()
                    .Where(parameter => parameter.ParameterType != typeof(CancellationToken))
                    .Select(parameter => new AgentToolParameterDescriptor
                    {
                        Name = parameter.Name ?? string.Empty,
                        TypeName = AgentToolReflectionHelper.FormatTypeName(parameter.ParameterType),
                        IsRequired = !parameter.HasDefaultValue && parameter.ParameterType.IsValueType && Nullable.GetUnderlyingType(parameter.ParameterType) == null,
                        Description = AgentToolReflectionHelper.GetDescriptionOrEmpty(parameter)
                    })
                    .ToArray();

                return new AgentToolFunctionDescriptor
                {
                    ToolName = functionName!,
                    PluginName = pluginName,
                    FunctionName = functionName!,
                    Description = AgentToolReflectionHelper.GetDescriptionOrEmpty(method),
                    Scope = scope,
                    AppId = appId,
                    Parameters = parameters,
                    Method = method,
                    ToolInstance = tool
                };
            })
            .ToList();
    }

    private static object?[] BuildInvocationArguments(
        AgentToolFunctionDescriptor function,
        IReadOnlyDictionary<string, JsonElement> parameters,
        CancellationToken cancellationToken)
    {
        var methodParameters = function.Method.GetParameters();
        var args = new object?[methodParameters.Length];

        for (var index = 0; index < methodParameters.Length; index++)
        {
            var parameter = methodParameters[index];

            if (parameter.ParameterType == typeof(CancellationToken))
            {
                args[index] = cancellationToken;
                continue;
            }

            if (parameters.TryGetValue(parameter.Name ?? string.Empty, out var value))
            {
                args[index] = ConvertParameterValue(value, parameter.ParameterType);
                continue;
            }

            if (parameter.HasDefaultValue)
            {
                args[index] = parameter.DefaultValue;
                continue;
            }

            if (!parameter.ParameterType.IsValueType || Nullable.GetUnderlyingType(parameter.ParameterType) != null)
            {
                args[index] = null;
                continue;
            }

            throw new InvalidOperationException($"Missing required parameter '{parameter.Name}' for tool '{function.FunctionName}'.");
        }

        return args;
    }

    private static object? ConvertParameterValue(JsonElement value, Type targetType)
    {
        if (targetType == typeof(JsonElement))
        {
            return value;
        }

        if (targetType == typeof(string))
        {
            return value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : value.GetRawText();
        }

        if (targetType == typeof(string[]))
        {
            return JsonSerializer.Deserialize<string[]>(value.GetRawText());
        }

        if (targetType == typeof(Dictionary<string, string>))
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(value.GetRawText());
        }

        var effectiveType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        return JsonSerializer.Deserialize(value.GetRawText(), effectiveType);
    }

    private static async Task<AgentToolExecutionResult> UnwrapInvocationResultAsync(string toolName, object? invocationResult)
    {
        switch (invocationResult)
        {
            case AgentToolExecutionResult directResult:
                return directResult;
            case Task<AgentToolExecutionResult> resultTask:
                return await resultTask;
            case Task task:
                await task;
                var resultProperty = task.GetType().GetProperty("Result");
                var result = resultProperty?.GetValue(task);
                return result switch
                {
                    AgentToolExecutionResult typedResult => typedResult,
                    string content => AgentToolExecutionResult.Ok(content),
                    not null => AgentToolExecutionResult.Ok(JsonSerializer.Serialize(result), result),
                    _ => AgentToolExecutionResult.Ok(null)
                };
            case string content:
                return AgentToolExecutionResult.Ok(content);
            case not null:
                return AgentToolExecutionResult.Ok(JsonSerializer.Serialize(invocationResult), invocationResult);
            default:
                return AgentToolExecutionResult.Fail($"Tool '{toolName}' returned no result.");
        }
    }
}