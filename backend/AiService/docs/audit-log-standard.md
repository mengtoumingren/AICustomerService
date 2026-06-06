# 审计日志规范

## 核心原则

每个需要通过事件总线发布审计日志的服务，必须遵循以下规范。

---

## 1. 字段填充规则

发布 `AuditLogCreatedIntegrationEvent` 时，必须按以下规则填充字段：

| 字段 | 必填 | 规则 |
|---|---|---|
| `ServiceName` | 是 | 统一使用 `"applications-service"`、`"conversation-service"` 等 kebab-case 格式 |
| `ActionType` | 是 | 使用 `AuditActionTypes` 中的常量，不得使用魔术字符串 |
| `ResourceType` | 是 | 操作对象的资源类型，如 `"Application"`、`"Ticket"`、`"Conversation"` |
| `ResourceId` | 是 | 操作对象的主键（字符串形式） |
| `Description` | 是 | 中文描述操作内容，便于审计日志直接阅读 |
| `Result` | 是 | `"Success"` / `"Failed"` / `"Rejected"` |
| `AccountId` | 条件 | **平台用户操作时必填**，值为 `ICurrentUser.Id`（Guid）。客户操作时填 `null` |
| `CustomerId` | 条件 | **客户操作时必填**，值为客户标识（string）。平台用户操作时填 `null` |
| `OperatorName` | 是 | 操作者账号名（平台用户为 `ICurrentUser.Account`，客户为 `customerId`） |
| `OperatorSource` | 是 | `AiUserSources.Platform` 或 `AiUserSources.Application` |
| `AppId` | 条件 | 关联应用的操作必填，如会话、工单、知识库相关操作 |

### 判定是平台用户还是客户

```csharp
if (_currentUser.UserSource == AiUserSources.Platform)
{
    // 平台成员操作 → 填充 AccountId，CustomerId 留 null
    event.AccountId = _currentUser.Id;
    event.CustomerId = null;
}
else
{
    // 客户操作 → 填充 CustomerId，AccountId 留 null
    event.AccountId = null;
    event.CustomerId = customerId; // 从当前上下文获取
}
```

---

## 2. 操作类型命名规范

`AuditActionTypes` 中的常量命名规则：

```
{资源}{动作}
```

- Identity: `UserLogin`, `UserCreated`, `UserUpdated`
- Teams: `TeamCreated`, `MemberInvited`, `MemberRemoved`
- Applications: `ApplicationCreated`, `AppMemberAdded`, `AppMemberRemoved`
- Conversation: `ConversationClosed`, `MessageSensitiveDetected`
- Ticket: `TicketCreated`, `TicketProcessed`, `TicketClosed`

**新增操作类型时必须先添加到 `AuditActionTypes`，不得使用硬编码字符串。**

---

## 3. 发布时机

审计日志必须在**持久化操作成功完成后**发布：

```csharp
await _dbContext.SaveChangesAsync(cancellationToken);

// 仅在 eventBus 可用时发布
if (_eventBus != null)
{
    await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
    {
        // ...
    });
}
```

- 前置检查：任何 `_eventBus` 的使用都必须判空（`if (_eventBus != null)`）
- 位置：`await _dbContext.SaveChangesAsync()` 之后，方法 return 之前
- 失败处理：审计日志发布失败不影响业务操作（不抛异常、不回滚事务）

---

## 4. 缺失审计日志的补救

如果发现某个变更操作缺少审计日志，应立即补充。典型易遗漏的操作包括：

- 配置变更（更新应用配置、登录配置）
- 成员管理（添加/移除成员、变更成员状态）
- 状态变更（启用/停用应用、启用/停用用户）
- 密码修改
- 知识库操作（增删改分类和条目）

---

## 5. 注入 ICurrentUser

需要获取当前用户上下文的服务，通过构造函数注入 `ICurrentUser`：

```csharp
private readonly ICurrentUser _currentUser;

public XxxService(..., ICurrentUser currentUser, ...)
{
    _currentUser = currentUser;
}
```

`ICurrentUser` 已在 `Frameworks.Authentication` 中注册，所有 Host 项目均已配置认证中间件。

---

## 6. CustomerId 字段说明

`AuditLogEntry` 表中的 `CustomerId` 字段（`varchar(200)`）用于记录**应用客户的标识**。

- 平台成员操作的审计日志该字段为 `null`
- 客户操作（如客户发消息、创建工单）必须填充该字段
- 数据库已为该字段创建索引
