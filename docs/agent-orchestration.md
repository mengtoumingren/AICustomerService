# AI 坐席编排 (Agent Orchestration)

## 概述

AI 坐席编排系统是 AiService 的核心能力之一，负责将 LLM (大语言模型) 与工具调用、技能系统和知识库整合，实现智能客服对话。

```
用户输入 ──▶ 会话管理 ──▶ 坐席编排 ──▶ LLM 调用
                         │    │
                         │    └──▶ 工具执行
                         │         │
                         │    ┌────┴────────┐
                         │    │ 知识库搜索   │
                         │    │ HTTP 请求    │
                         │    │ 创建工单     │
                         │    │ 发送邮件     │
                         │    │ 转人工       │
                         │    └─────────────┘
                         │
                         └──▶ 技能系统
                              │
                         ┌────┴────────┐
                         │ 内置技能     │
                         │ 自定义技能   │
                         └─────────────┘
```

## 技术栈

- **LLM 集成**: Microsoft.SemanticKernel
- **模型协议**: OpenAI Compatible API (支持 DeepSeek、OpenAI、Ollama 等)
- **工具系统**: 自定义 `IAgentTool` 接口 + `AgentToolRegistry`
- **技能系统**: `BuiltInSkill` + 用户自定义 SKILL.md

## 模型配置

通过 `AgentCompletionOptions` 配置，支持多种模型提供商：

```json
{
  "AgentCompletion": {
    "Provider": "OpenAICompatible",    // 或 "Ollama"
    "Model": "deepseek-v4-flash",
    "BaseUrl": "https://api.deepseek.com",
    "ApiKey": "${OPENAI_API_KEY}",
    "OrganizationId": "deepseek",
    "ServiceId": "agent-chat",
    "MaxIterations": 8,
    "DisableThinkingMode": true,
    "SystemPrompt": "You are the platform agent for an AI customer service system..."
  }
}
```

### 支持的 Provider

| Provider | 说明 | 典型用途 |
|----------|------|---------|
| `OpenAICompatible` | 兼容 OpenAI API 格式的模型 | DeepSeek、OpenAI、Azure OpenAI 等 |
| `Ollama` | 本地 Ollama 部署 | 本地开发、数据隐私敏感场景 |

Multi-Provider 支持：不同应用可以配置不同的模型提供商和参数。

## 工具系统 (Tool System)

### 工具接口

所有工具实现 `IAgentTool` 接口：

```csharp
public interface IAgentTool
{
    string Name { get; }              // 工具名称
    string Description { get; }       // 工具描述（LLM 理解用）
    string InputDescription { get; }  // 输入参数说明
    Task<AgentToolExecutionResult> ExecuteAsync(
        AgentToolContext context,
        IReadOnlyDictionary<string, JsonElement> parameters,
        CancellationToken cancellationToken);
}
```

工具还可以实现 `IAgentToolScope` 接口来声明可用范围：

| Scope | 说明 |
|-------|------|
| `Customer` | 客户自助场景可用 |
| `Agent` | 客服坐席场景可用 |
| `All` | 两者都可用 |

### 内置工具

| 工具名 | 类名 | 用途 | 范围 |
|--------|------|------|------|
| `knowledge_base_search` | KnowledgeBaseSearchTool | 搜索知识库条目 | All |
| `conversation_message_search` | ConversationMessageSearchTool | 搜索历史对话消息 | Agent |
| `http_request` | HttpRequestTool | 发送外部 HTTP 请求（集成第三方 API） | Agent |
| `email_sender` | EmailSenderTool | 发送邮件 | Agent |
| `transfer_to_human_service` | TransferToHumanServiceTool | 转接人工客服 | Customer |
| `create_ticket` | CreateTicketTool | 创建工单 | Agent |
| `get_ticket_detail` | GetTicketDetailTool | 查询工单详情 | Agent |
| `echo` | EchoTool | 回声测试（调试用） | All |
| `get_order_info` | OrderTool | 查询订单信息（示例） | Agent |
| `string_utils` | StringUtilsTool | 字符串处理工具（调试用） | All |

### 自定义工具 (Custom Tools)

用户可以通过 `CustomToolService` 为应用注册自定义工具。自定义工具有两种形式：

1. **代码包工具 (Tool Package)**：上传 .NET 程序集，通过 `IToolHostService` 动态加载
2. **API 工具**：配置 HTTP 请求模板，由 `HttpRequestTool` 执行

自定义工具按应用隔离，注册后通过 `AgentToolRegistry` 统一管理。

### 工具注册与发现

`AgentToolRegistry` 是工具系统的核心注册表，在服务启动时收集所有注册的工具：

```
服务启动 ──▶ 扫描 IAgentTool 实现 ──▶ 注册到 Registry
               │                          │
               ├── 内置工具                ├── 按名称索引
               ├── 自定义工具              ├── 按 Scope 过滤
               └── ToolPackage 动态加载     └── 按 AppId 隔离
```

### 执行流程

```
LLM 决定调用工具 ──▶ Registry.ExecuteAsync()
                        │
               ┌────────┴────────┐
               │ 查找工具函数      │
               │ 构建参数         │
               └────────┬────────┘
                        ▼
               工具实例.ExecuteAsync()
                        │
               ┌────────┴────────┐
               │ 成功 → AgentToolExecutionResult.Ok() │
               │ 失败 → AgentToolExecutionResult.Fail()│
               └────────┬────────┘
                        ▼
                 结果返回给 LLM
```

工具执行结果被序列化后返回给 LLM，LLM 根据结果决定下一步操作（继续对话、调用其他工具或结束）。

## 技能系统 (Skill System)

技能系统为 AI 坐席提供领域特定的行为指令，影响 LLM 的 system prompt。

### 内置技能 (Built-in Skills)

内置技能通过 `BuiltInSkill` 抽象基类实现，系统启动时自动注册：

```csharp
public abstract class BuiltInSkill
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract string Content { get; }     // Markdown 指令内容
    public virtual AgentSkillScope AvailableScopes => AgentSkillScope.Agent;
}
```

| 内置技能 | 用途 |
|----------|------|
| `KnowledgeBaseSearchSkill` | 知识库搜索指令（告诉 LLM 何时/如何搜索知识库） |
| `ConversationMessageSearchSkill` | 历史消息搜索指令 |

### 自定义技能 (User-defined Skills)

用户可以通过管理后台为应用创建自定义技能，格式为 SKILL.md：

```markdown
---
name: order-inquiry-handler
description: Handle customer inquiries about order status, shipping, and returns
allowed-tools: knowledge_base_search http_request
---

When a customer asks about their order, follow these steps:

1. **Verify customer identity**: Ask for their order number.
2. **Search knowledge base**: Use `knowledge_base_search` for shipping/return policies.
3. **Provide information**: Summarize the relevant policy or order status.
```

技能通过 `IAgentService` 管理，支持 CRUD、启用/禁用、作用域过滤。

### 技能合并

`BuiltInSkillResolver` 将内置技能和用户自定义技能合并，作为 system prompt 的一部分传递给 LLM。技能的作用域 (`AgentSkillScope`) 决定了该技能在客户自助还是坐席场景下生效。

## 坐席调用流程

完整的 AI 坐席调用流程如下：

```
1. 客户发送消息
       │
2. Conversation.Host 接收消息
       │
3. 发布 CustomerMessageIntegrationEvent
       │
4. Agents.Host 接收事件
       │
5. AgentInvocationService.InvokeAgentAsync()
       │
       ├─ a. 获取已启用的技能
       ├─ b. 构建 System Prompt (技能 + 工具描述)
       ├─ c. 获取历史消息作为对话上下文
       ├─ d. 调用 LLM (SemanticKernel)
       │
6. LLM 返回 (文本 / 工具调用)
       │
       ├── 文本回复 ──▶ 发送回 Conversation.Host
       │
       └── 工具调用 ──▶ Registry.ExecuteAsync()
                        │
                        ▼
               工具结果 ──▶ 再次调用 LLM (迭代)
                                  │
                          直到达到 MaxIterations
                                  │
                                  ▼
                          最终回复 ──▶ 发送给客户
```

### 流式响应 (Streaming)

`InvokeAgentStreamingAsync()` 支持 SSE (Server-Sent Events) 流式输出，LLM 的回复以 chunk 形式实时推送给前端。

### 迭代控制

- `MaxIterations`: 最大迭代次数（默认 8），防止工具调用陷入死循环
- `DisableThinkingMode`: 禁用思考模式，减少 Token 消耗
- `Temperature`: 可配置（通过 `InvokeAgentRequestDto` 传入）

### 调用参数 (InvokeAgentRequestDto)

| 参数 | 说明 |
|------|------|
| `AppId` | 应用 ID，用于隔离配置 |
| `Input` | 用户输入消息 |
| `Scope` | 技能作用域过滤 |
| `MaxIterations` | 最大调用迭代次数 |
| `Temperature` | LLM 温度参数 |
| `LoadSkills` | 是否加载技能 |
| `DisableTools` | 是否禁用工具 |

## 模型提供商管理 (Model Provider)

`IModelProviderService` 支持每个应用独立配置模型提供商：

- 应用级别配置覆盖全局默认
- 支持运行时动态切换模型
- 可通过管理后台 UI 配置

## 审计与统计

- `IAgentCallRecordService`: 记录每次 AI 调用（包括工具调用、Token 消耗等）
- `IAgentStatisticsService`: 统计坐席使用情况（调用次数、响应时间等）
- 审计日志通过 EventBus 发布到 AuditLog 服务持久化

## 与知识库集成

AI 坐席通过以下方式与 KnowledgeBase 集成：

1. **语义搜索**: `KnowledgeBaseSearchTool` 调用 KnowledgeBase 服务的向量搜索 API
2. **技能引导**: `KnowledgeBaseSearchSkill` 在 system prompt 中指导 LLM 如何搜索知识库
3. **结果引用**: 搜索结果以 Markdown 格式返回给 LLM，LLM 可以引用知识库条目

## 与工单系统集成

AI 坐席可以主动创建和查询工单：

- `CreateTicketTool`: 根据对话内容创建工单
- `GetTicketDetailTool`: 查询工单详情和状态

## 转人工 (Human Handoff)

当 AI 坐席无法处理客户问题时，通过 `TransferToHumanServiceTool` 触发转人工流程：

1. 工具调用 → 发布 `HumanServiceQueueEntryCreatedEvent`
2. Conversation.Host 接收事件 → 将客户加入排队队列
3. 坐席端收到通知 → 坐席认领会话
4. 坐席接管后，客户与坐席实时对话
