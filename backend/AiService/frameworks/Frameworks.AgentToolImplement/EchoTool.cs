using System.ComponentModel;
using System.Text.Json;
using Frameworks.AgentToolAbstractions;
using Microsoft.SemanticKernel;

namespace Frameworks.AgentToolImplement;

public class EchoTool : IAgentTool
{
    public string Name => "echo";

    public string Description => "回声测试工具。将收到的消息原样返回，用于验证自定义工具加载和执行链路是否正常。";

    public string InputDescription => "message: 需要回声的消息内容";

    public Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        var message = AgentToolValueReader.GetRequiredString(parameters, "message");
        return Echo(message, cancellationToken);
    }

    [KernelFunction]
    [Description("回声测试工具。将收到的消息原样返回，用于验证自定义工具加载和执行链路是否正常。")]
    public Task<AgentToolExecutionResult> Echo(
        [Description("需要回声的消息内容")] string message,
        CancellationToken cancellationToken)
    {
        var result = new { message, timestamp = DateTime.UtcNow };
        var content = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        return Task.FromResult(AgentToolExecutionResult.Ok(content, result));
    }
}
