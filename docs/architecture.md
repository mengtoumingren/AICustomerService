# 系统架构

## 整体架构概览

AiService 采用**微服务 + 单体网关**的混合架构。后端由 8 个微服务和 1 个 API 网关组成，前端以 pnpm workspace 管理多应用。

```
┌──────────────────────────────────────────────────────────────────┐
│                         客户端层                                   │
│  ┌─────────────────┐  ┌──────────────────┐  ┌─────────────────┐ │
│  │  客户聊天窗口     │  │  坐席管理后台     │  │  营销官网        │ │
│  │  (内嵌JS/网页)   │  │  (React SPA)    │  │  (React SPA)    │ │
│  └────────┬────────┘  └────────┬─────────┘  └────────┬────────┘ │
└───────────┼────────────────────┼─────────────────────┼───────────┘
            │                    │                     │
┌───────────┼────────────────────┼─────────────────────┼───────────┐
│           ▼                    ▼                     ▼           │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │              API 网关 (YARP Reverse Proxy)                 │   │
│  │              http://localhost:5233                        │   │
│  │  路由规则: /{service-name}/api/{**path} → 对应微服务       │   │
│  └────────┬─────────┬──────────┬──────────┬────────┬────────┘   │
│           │         │          │          │        │            │
│  ┌────────▼──┐ ┌───▼────┐ ┌──▼────┐ ┌───▼───┐ ┌─▼──────┐     │
│  │ Identity  │ │ Teams  │ │ Apps  │ │  KB   │ │ Agents │     │
│  │ :5271     │ │ :5272  │ │ :5273 │ │ :5274 │ │ :5275  │     │
│  │ 认证/用户  │ │ 团队   │ │ 应用  │ │ 知识库 │ │ AI坐席 │     │
│  └────┬──────┘ └───┬────┘ └───┬───┘ └───┬───┘ └───┬────┘     │
│       │            │          │         │         │          │
│  ┌────▼────────────▼──────────▼─────────▼─────────▼──────┐   │
│  │              Conversat│on :5276                        │   │
│  │              对话/消息/转人工/分派                      │   │
│  └────────────────────────┬──────────────────────────────┘   │
│                           │                                   │
│  ┌────────────────────────▼──────────────────────────────┐   │
│  │              基础设施层                                  │   │
│  │  PostgreSQL │ Redis │ RabbitMQ │ Consul │ Qdrant       │   │
│  └───────────────────────────────────────────────────────┘   │
│                                                               │
│  ┌───────────────────────────────────────────────────────┐   │
│  │              共享框架层                                   │   │
│  │  Auth │ EventBus │ ServiceComm │ SignalR │ ...          │   │
│  └───────────────────────────────────────────────────────┘   │
└───────────────────────────────────────────────────────────────┘
```

## 核心设计原则

| 原则 | 说明 |
|------|------|
| **服务自治** | 每个微服务拥有独立的数据库，通过 API 或事件总线通信 |
| **统一网关** | YARP 反向代理作为统一入口，路由规则由 Consul 动态管理 |
| **异步通信** | 服务间异步事件通过 RabbitMQ 事件总线传递 |
| **同步通信** | 服务间同步调用通过 gRPC/HTTP + 签名鉴权的 InternalClient |
| **共享框架** | 通用能力（认证、事件总线、SignalR 等）封装为框架库 |
| **实时优先** | 对话基于 SignalR WebSocket，支持消息推送、在线状态 |

## 服务详情

### 1. 微服务

| 服务 | 端口 | 数据库 | 职责 |
|------|------|--------|------|
| **Identity.Host** | 5271 | `aiservice_identity` | 用户注册/登录、JWT 颁发、GitHub OAuth、角色权限 |
| **Teams.Host** | 5272 | `aiservice_teams` | 团队管理、组织架构、成员邀请 |
| **Applications.Host** | 5273 | `aiservice_applications` | 应用 CRUD、配置管理、成员标签 |
| **KnowledgeBase.Host** | 5274 | `aiservice_knowledgebase` | 知识库条目管理、向量索引、语义搜索 |
| **Agents.Host** | 5275 | `aiservice_agents` | AI 坐席编排、工具注册/执行、技能管理、模型配置 |
| **Conversation.Host** | 5276 | `aiservice_conversation` | 会话管理、消息路由、SignalR Hub、转人工、服务记录 |
| **Auditlog.Host** | 5277 | `aiservice_auditlog` | 操作审计日志 |
| **Ticket.Host** | 5278 | `aiservice_ticket` | 工单系统 |
| **Portal.Host** | 5195 | — | 落地门户页面 |

### 2. 网关 (Gateway)

基于 YARP (Yet Another Reverse Proxy) 构建，使用 Consul 动态管理路由。

**路由规则**：`/{service-name}/api/{**path}` → 对应微服务的 `:port`

例如：
- `GET /identity-service/api/auth/login` → Identity.Host:5271
- `POST /agents-service/api/agents/invoke` → Agents.Host:5275
- `WS /conversation-service/hubs/conversations` → Conversation.Host:5276 (SignalR)

网关还负责统一处理 CORS、认证转发和 OpenTelemetry 追踪。

### 3. All-in-One 宿主

`AllInOne.Host` 将所有微服务合并到单个进程中运行，适合本地开发和测试。内部通过 InternalClient 直接调用（不经过网络），降低开发环境复杂度。

## 通信模式

### 服务间同步通信 (ServiceCommunication)

基于 `ServiceClientBase` + `ServiceAuthorizeAttribute` 实现。每个服务注册为 Consul 中的命名服务，InternalClient 通过 HTTP 调用目标服务的 API，请求头携带签名 (`X-S2S-Timestamp`, `X-S2S-Nonce`, `X-S2S-Signature`) 进行服务间认证。

```
Agents.Host ──InternalClient──▶ Identity.Host (HTTP + 签名)
    │
    ├──▶ Applications.Host
    ├──▶ KnowledgeBase.Host
    ├──▶ Conversation.Host
    └──▶ Ticket.Host
```

### 服务间异步通信 (EventBus)

基于 CAP (DotNetCore.CAP) + RabbitMQ 实现的事件总线。服务通过发布/订阅模式解耦：

**点对点订阅** (`AddDynamicP2pSubscription`): 消息只有一个消费者处理
**广播订阅** (`AddDynamicBroadcastSubscription`): 消息分发给所有订阅服务

典型事件流：
```
Customer ──发送消息──▶ Conversation.Host ──发布──▶ RabbitMQ
                                                      │
                                          ┌───────────┴───────────┐
                                          ▼                       ▼
                                   Agents.Host           Auditlog.Host
                                  (处理 AI 回复)         (记录审计日志)
```

### 实时通信 (SignalR)

`ManagedSignalRHub` 封装了 SignalR 连接管理，提供：
- 连接身份解析 (`IConnectionIdentityResolver`)
- 连接注册/注销 (`ISignalRConnectionRegistry`)
- 单设备连接强制下线
- Group 管理（加入/离开）

`ConversationHub` 是主要的 SignalR Hub，处理客户与坐席之间的实时消息。

## 共享框架库

| 框架 | 职责 |
|------|------|
| **Frameworks.Authentication** | JWT 认证、服务间鉴权、当前用户上下文 |
| **Frameworks.Consul** | 服务注册、健康检查、配置动态刷新 |
| **Frameworks.EventBus** / **EventBusCAP** / **EventBusRabbitMQ** | 事件总线抽象、CAP 集成、RabbitMQ 实现 |
| **Frameworks.ServiceCommunication** | 服务间 HTTP 调用、请求签名、认证 |
| **Frameworks.SignalR** | SignalR 连接管理、Hub 基类 |
| **Frameworks.Api** | 统一 API 响应格式、异常过滤、Swagger 集成 |
| **Frameworks.Redis** | Redis 缓存、分布式锁 |
| **Frameworks.AgentToolAbstractions** | AI 工具接口抽象（详见 Agent 文档） |
| **Frameworks.AgentToolImplement** | 内置工具实现 |
| **Frameworks.OpenTelemetry** | 分布式追踪 (OTLP) |
| **Frameworks.VectorIndexing** | 向量索引抽象（pgvector） |
| **Frameworks.AuditLog.Abstractions** | 审计日志事件定义 |

## 前端架构

前端使用 pnpm workspace 组织多应用：

```
frontend/AiService/
├── apps/
│   ├── app/                 # 坐席管理后台 (React SPA)
│   │   ├── src/auth/        # 认证模块 (JWT + OAuth + 客户认证)
│   │   ├── src/features/    # 领域功能模块
│   │   │   ├── conversation/  # 对话管理
│   │   │   ├── agents/       # 坐席工具配置
│   │   │   ├── knowledge/    # 知识库管理
│   │   │   └── ...
│   │   ├── src/plugins/     # 插件系统
│   │   └── src/lib/         # 工具库 (HTTP, SignalR)
│   └── marketing/           # 营销官网
├── packages/
│   ├── ui/                  # 共享 UI 组件库
│   ├── tokens/              # 设计 Token (颜色/间距/字体)
│   ├── utils/               # 工具函数
│   └── config/              # ESLint、Stylelint、Tailwind 配置
```

### 前端关键依赖

- **React 18** + **TypeScript**
- **Vite** 构建工具
- **TailwindCSS** 样式框架
- **React Router** 路由管理
- **SignalR @microsoft/signalr** 实时通信
- **Ant Design** 部分 UI 组件

## 基础设施

| 组件 | 用途 | 部署方式 |
|------|------|---------|
| PostgreSQL 16 | 主数据库（每个服务独立数据库） | Docker Compose / 系统安装 |
| Redis 7 | 缓存、分布式锁、SignalR 背板 | Docker Compose / 系统安装 |
| RabbitMQ 3.13 | 事件总线 | Docker Compose / 系统安装 |
| Consul 1.19 | 服务注册与发现、健康检查 | Docker Compose / 系统安装 |
| Qdrant | 向量数据库（知识库语义搜索） | Docker Compose / 系统安装 |
| Nginx | HTTPS 终结、静态文件服务、反向代理 | 系统安装 |

基础设施一键启动：
```bash
docker compose -f deploy/infrastructure/docker-compose.yml up -d
```

## 部署拓扑

生产环境部署拓扑：

```
                         Internet
                            │
                            ▼
                         Nginx (443)
                     ┌──────┴──────┐
                     │             │
               Marketing SPA   App SPA
               (静态文件)       (静态文件)
                                    │
                            ┌───────┴───────┐
                            │ API Gateway   │
                            │ :5233         │
                            └───┬───┬───┬───┘
                                │   │   │
                   ┌────────────┼───┼───┼────────────┐
                   │            │   │   │            │
               Identity    Teams  App  KB         Agents
               :5271       :5272 :5273 :5274       :5275
                       Conversation  Ticket  Auditlog
                       :5276         :5278   :5277
```

每个微服务仅监听 `127.0.0.1`，通过 Nginx + 网关统一对外暴露。

详见 [部署文档](../deploy/README.md)。
