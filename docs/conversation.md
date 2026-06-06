# 会话管理 (Conversation)

## 概述

会话管理系统负责客户与 AI 坐席/人工坐席之间的实时消息交互，涵盖会话生命周期管理、消息路由、转人工排队、服务记录等功能。

```
客户 ──▶ SignalR ──▶ Conversation.Host ──▶ (消息处理)
 │                                                │
 │   ┌────────────────────────────────────────────┘
 │   │
 ├──▶ AI 坐席 (Agents.Host)
 │      └──▶ 工具执行 / 技能匹配 / LLM 回复
 │
 ├──▶ 人工坐席 (通过 SignalR 群组)
 │      └──▶ 坐席管理后台实时接收消息
 │
 └──▶ 事件总线 (RabbitMQ)
        └──▶ AuditLog: 记录审计日志
```

## 会话生命周期

一个完整的会话经历以下状态：

```
创建 ──▶ AI 服务 ──▶ 转人工 ──▶ 排队 ──▶ 人工服务 ──▶ 结束
 │         │           │          │           │
 │    AI 回复消息      │    客户排队等待   服务记录归档
 │                     │                     │
 │               AI 无法处理           手动/自动结束
 │               客户主动请求转人工
```

### 会话状态机

| 状态 | 说明 | 触发条件 |
|------|------|----------|
| `Created` | 会话已创建 | 客户首次发送消息 |
| `AiServing` | AI 坐席服务中 | 消息分配给 AI |
| `PendingDispatch` | 等待分配人工坐席 | 客户请求转人工 / AI 触发转人工 |
| `InService` | 人工坐席服务中 | 坐席认领会话 |
| `Closed` | 会话已结束 | 坐席结束 / 客户离开 / 超时结束 |

## SignalR 实时通信

### 架构

```
┌─────────────┐  SignalR WebSocket   ┌──────────────────┐
│  客户端      │ ◄──────────────────▶ │  ConversationHub  │
│  (浏览器)    │                       │  (ManagedSignalR) │
└─────────────┘                       └────────┬─────────┘
                                               │
                                  ┌────────────┴────────────┐
                                  │  连接注册 / 身份解析     │
                                  │  ISignalRConnectionRegistry│
                                  │  IConnectionIdentityResolver│
                                  └─────────────────────────┘
```

### ConversationHub

`ConversationHub` 继承自 `ManagedSignalRHub`，提供以下功能：

| 方法 | 说明 |
|------|------|
| `OnConnectedAsync` | 客户端连接时触发，注册连接、发布客户上线事件 |
| `OnDisconnectedAsync` | 客户端断开时触发，清理连接、发布客户离线事件 |
| `JoinApplicationAsync(appId)` | 加入应用的 SignalR 群组（接收应用级消息） |
| `LeaveApplicationAsync(appId)` | 离开应用群组 |
| `JoinSessionAsync(sessionId)` | 加入会话群组（接收会话级消息） |
| `LeaveSessionAsync(sessionId)` | 离开会话群组 |

### 连接管理

`ISignalRConnectionRegistry` 管理所有活跃的 SignalR 连接：

- **按用户索引**: 获取用户的所有活跃连接
- **按设备索引**: 支持单设备连接强制下线
- **群组管理**: 连接加入/离开应用和会话群组

连接身份格式：`{appId}:{userSource}:{customerId}`

| userSource | 说明 |
|------------|------|
| `app` | 坐席端登录用户 |
| `application` | 客户端的客户用户 |

### 前端集成

#### 坐席端 (Agent)
```typescript
const connection = createAgentConversationConnection({
  appId: "your-app-id",
  conversationSessionId: "session-id",
  onMessage: (payload) => {
    // 处理收到的消息
  },
});
```

#### 客户端 (Customer)
```typescript
const connection = createCustomerConversationConnection({
  appId: "your-app-id",
  conversationSessionId: "session-id",
  onMessage: (payload) => {
    // 处理收到的消息
  },
});
```

前端使用 `@microsoft/signalr` 库，通过 **LongPolling** 模式连接（兼容性优先），支持自动重连。

## 消息流

### 客户发送消息

```
客户 ──▶ API: POST SendCustomerMessage
         │
         ├──▶ 创建/获取会话 (GetOrCreateConversationAsync)
         │
         ├──▶ 持久化消息到数据库
         │
         ├──▶ 通过 SignalR 推送给坐席端
         │
         └──▶ 发布 CustomerMessageIntegrationEvent
                  │
           ┌──────┴──────┐
           ▼              ▼
      Agents.Host    Auditlog.Host
     (AI 坐席处理)   (记录审计日志)
```

### AI 坐席回复

```
Agents.Host 接收事件
    │
    ├── InvokeAgentAsync()
    │   ├── 获取应用技能
    │   ├── 获取历史消息
    │   └── 调用 LLM
    │
    ├── LLM 返回回复
    │
    └── 通过 InternalClient 调用 Conversation API
        └── SendAgentMessageAsync()
            ├── 持久化消息
            └── SignalR 推送给客户
```

### 转人工流程

```
客户请求转人工 (RequestHumanServiceAsync)
    │
    ├── 创建排队条目
    │
    ├── 发布 HumanServiceQueueEntryCreatedEvent
    │       │
    │       └── 坐席端收到排队通知
    │
    ├── 自动分派 (TagMatchDispatchStrategy)
    │   ├── 获取所有可用坐席
    │   ├── 获取坐席标签和工作负载
    │   ├── LLM 分析选择最佳坐席
    │   └── 手动或自动分配
    │
    └── 坐席认领会话 (ClaimHumanServiceAsync)
        ├── 更新会话状态为 InService
        └── 创建服务记录
```

## 分派策略

### TagMatchDispatchStrategy（默认）

基于标签匹配的智能分派策略，使用 LLM 分析坐席标签和工作负载：

1. 获取应用中所有启用客服功能的成员
2. 查询每个成员的标签（维度 + 标签值）
3. 统计每个成员当前的活跃服务会话数
4. 构建 LLM prompt，让 AI 分析选择最合适的坐席
5. 降级策略：LLM 分析失败时随机选择低负载坐席

### RoundRobinDispatchStrategy（可选）

轮询分派策略，按顺序轮流分配。

### 手动分派

坐席管理员可以手动将排队客户分配给特定坐席：
```csharp
Task<HumanServiceQueueEntryDto> ManualDispatchAsync(
    string appId, Guid queueEntryId, string agentUserId);
```

## 服务记录

每次人工服务会话都会生成一份服务记录 (`ConversationServiceRecord`)，包含：

| 字段 | 说明 |
|------|------|
| `ConversationSessionId` | 所属会话 |
| `CustomerId` | 客户标识 |
| `AgentUserId` | 服务坐席 |
| `StartedAtUtc` | 服务开始时间 |
| `EndedAtUtc` | 服务结束时间 |
| `EndType` | 结束类型（坐席结束、客户离开、AI 接回等） |
| `EndReasonType` | 结束原因分类 |
| `EndReasonContent` | 结束原因描述 |

### 结束类型

| EndType | 说明 |
|---------|------|
| `AgentEnded` | 坐席主动结束 |
| `CustomerLeft` | 客户离开 |
| `Timeout` | 超时自动结束 |
| `ReturnedToAi` | 转回 AI 坐席 |

## 后台服务

### ConversationAutoDispatchBackgroundService

定时检查排队队列，自动分配等待客户给空闲坐席。

### ConversationInactivityMonitorBackgroundService

监控长时间无响应的会话，自动超时结束：

- 客户无响应超时 → 自动结束会话
- 坐席无响应超时 → 通知坐席或重新排班

## PII 检测

`PiiDetectionService` 在消息中检测敏感信息（如手机号、身份证号等），支持配置掩码规则和检测策略。

## 插件系统 (Conversation Plugin)

`ConversationPluginService` 支持在对话中添加富媒体消息：

- Rich Card 渲染
- 自定义消息格式
- 插件消息渲染器 (前端 React 组件)

前端通过 `plugins/` 目录管理插件，支持动态加载和事件总线通信。

## 客户认证 (Customer Auth)

客户通过 `ClientLoginConfiguration` 配置登录方式：

- 匿名访客（不登录直接聊天）
- 自定义登录（OAuth / JWT）
- 内嵌 Token 认证

前端通过 `CustomerAuthProvider` 管理客户认证状态，`customer-session.ts` 维护客户 Session Token。
