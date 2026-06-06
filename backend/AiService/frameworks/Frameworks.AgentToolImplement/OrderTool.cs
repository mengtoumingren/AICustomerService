using System.ComponentModel;
using System.Text.Json;
using Frameworks.AgentToolAbstractions;
using Microsoft.SemanticKernel;

namespace Frameworks.AgentToolImplement;

public class OrderTool : IAgentTool
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string Name => "order";

    public string Description => "订单查询工具。支持查询订单详情和物流明细信息。";

    public string InputDescription => "提供查询订单详情和物流明细功能。";

    public Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        var operation = AgentToolValueReader.GetRequiredString(parameters, "operation");
        return operation.ToLowerInvariant() switch
        {
            "detail" => GetOrderDetail(
                AgentToolValueReader.GetRequiredString(parameters, "orderId"),
                cancellationToken),
            "logistics" => GetLogisticsDetail(
                AgentToolValueReader.GetRequiredString(parameters, "orderId"),
                cancellationToken),
            _ => Task.FromResult(AgentToolExecutionResult.Fail($"Unknown operation '{operation}'. Supported: detail, logistics"))
        };
    }

    [KernelFunction]
    [Description("根据订单号查询订单详情，包括订单状态、商品信息、金额、收货地址等。")]
    public Task<AgentToolExecutionResult> GetOrderDetail(
        [Description("订单号，例如：ORD202605180001")] string orderId,
        CancellationToken cancellationToken)
    {
        var detail = new
        {
            orderId,
            status = "已发货",
            createdAt = "2026-05-18 10:30:00",
            totalAmount = 299.99m,
            paymentMethod = "微信支付",
            receiver = new
            {
                name = "张三",
                phone = "138****5678",
                address = "广东省深圳市南山区科技园南路1号"
            },
            items = new[]
            {
                new { name = "无线蓝牙耳机", quantity = 1, price = 199.99m },
                new { name = "充电保护壳", quantity = 1, price = 100.00m }
            }
        };

        var content = JsonSerializer.Serialize(detail, JsonOptions);
        return Task.FromResult(AgentToolExecutionResult.Ok(content, detail));
    }

    [KernelFunction]
    [Description("根据订单号查询物流明细，包括物流公司、运单号、物流轨迹等。")]
    public Task<AgentToolExecutionResult> GetLogisticsDetail(
        [Description("订单号，例如：ORD202605180001")] string orderId,
        CancellationToken cancellationToken)
    {
        var logistics = new
        {
            orderId,
            carrier = "顺丰速运",
            trackingNumber = "SF1234567890",
            status = "运输中",
            traces = new[]
            {
                new { time = "2026-05-18 18:00:00", location = "深圳分拣中心", description = "包裹已到达深圳分拣中心" },
                new { time = "2026-05-18 14:30:00", location = "深圳南山营业部", description = "快递员已揽收" },
                new { time = "2026-05-18 10:30:00", location = "深圳南山科技园", description = "订单已发货" }
            }
        };

        var content = JsonSerializer.Serialize(logistics, JsonOptions);
        return Task.FromResult(AgentToolExecutionResult.Ok(content, logistics));
    }
}
