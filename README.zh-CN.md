# AiService — AI 智能客服平台

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

基于 .NET 8+ 和 React 构建的现代化 AI 智能客服平台，具备智能对话管理、知识库、多渠道坐席工作台和完整的工单系统。

---

## 📦 快速开始（5 分钟跑起来）

### 前置条件

| 工具 | 版本 | 用途 |
|------|------|------|
| [Docker](https://docker.com) | 24+ | 启动基础设施（PostgreSQL, Redis 等） |
| [.NET SDK](https://dotnet.microsoft.com/download) | 8.0 | 编译运行后端 |
| [Node.js](https://nodejs.org) | 20+ | 构建前端 |
| [pnpm](https://pnpm.io) | 9+ | 前端包管理 |

### 第 1 步：启动基础设施

```bash
docker compose -f deploy/infrastructure/docker-compose.yml up -d
```

这会启动以下服务（均仅监听 `127.0.0.1`）：

| 服务 | 端口 | 用途 |
|------|------|------|
| PostgreSQL | 5432 | 主数据库 |
| Redis | 6379 | 缓存 / SignalR 背板 |
| RabbitMQ | 5672 | 服务间异步消息 |
| Consul | 8500 | 服务注册与发现 |
| Qdrant | 6333 | 向量数据库 |

首次启动会自动执行 `deploy/infrastructure/postgresql/init.sql`，创建 6 个业务数据库和 `aiservice` 用户。

### 第 2 步：配置 AI 模型

AiService 需要至少一个 API Key 才能正常运行（对话、知识库向量化用）：

```bash
# 方式一（推荐）：使用 .NET User Secrets
cd backend/AiService/hosts/AllInOne.Host
dotnet user-secrets init
dotnet user-secrets set "AgentCompletion:ApiKey" "sk-your-openai-compatible-api-key"
dotnet user-secrets set "Embedding:ApiKey" "sk-your-embedding-api-key"

# 方式二：使用环境变量
export AgentCompletion__ApiKey="sk-your-openai-compatible-api-key"
export Embedding__ApiKey="sk-your-embedding-api-key"
```

#### 支持的模型提供商

配置文件 `appsettings.json` 中的默认设置：
- **对话模型**：`AgentCompletion.Provider = OpenAICompatible`，默认 endpoint 为 `https://api.deepseek.com`（支持 DeepSeek、OpenAI 等兼容接口）
- **向量模型**：`Embedding.Provider = Ollama`，默认 endpoint 为 `http://localhost:11434`

如需更换模型，可通过 User Secrets 覆盖：

```bash
dotnet user-secrets set "AgentCompletion:BaseUrl" "https://api.openai.com/v1"
dotnet user-secrets set "AgentCompletion:Model" "gpt-4o"
```

### 第 3 步：启动后端（All-in-One 模式）

All-in-One 模式将所有微服务合并到单个进程中运行，适合本地开发：

```bash
cd backend/AiService/hosts/AllInOne.Host
dotnet run
```

服务启动后监听：
- **API**: http://localhost:5233（通过 YARP 网关）
- **健康检查**: http://localhost:5275/health

> 如需单独启动各个微服务，参考 `backend/AiService/setups/start-all-hosts.ps1`

### 第 4 步：启动前端

```bash
cd frontend/AiService
pnpm install
pnpm dev
```

前端开发服务器启动后：
- **管理后台**: http://localhost:5173
- **营销官网**: http://localhost:5174

### 第 5 步：验证运行

```bash
# 检查后端健康状态
curl http://localhost:5233/identity-service/api/health

# 访问管理后台
open http://localhost:5173
```

---

## 🏗️ 项目结构

```
├── backend/AiService/
│   ├── hosts/
│   │   ├── AllInOne.Host         ← 推荐开发入口（合并所有服务）
│   │   └── Frontend.Host         ← SPA 托管服务
│   ├── services/                 ← 微服务（各司其职）
│   │   ├── Identity.Host         ← 认证与用户管理
│   │   ├── Conversation.Host     ← 对话与消息
│   │   ├── Agents.Host           ← AI 坐席编排
│   │   ├── KnowledgeBase.Host    ← 知识库与向量搜索
│   │   ├── Applications.Host     ← 应用管理
│   │   ├── Teams.Host           ← 团队与组织
│   │   ├── Ticket.Host          ← 工单系统
│   │   ├── Auditlog.Host        ← 审计日志
│   │   └── Portal.Host          ← 落地门户
│   ├── gateway/                  ← API 网关（YARP 反向代理）
│   ├── frameworks/               ← 共享框架库
│   └── AiService.sln
├── frontend/AiService/
│   ├── apps/
│   │   ├── app                   ← 坐席管理后台（React）
│   │   └── marketing             ← 营销官网
│   └── packages/                 ← 共享包（UI 组件、工具函数）
├── deploy/                       ← 部署配置
│   ├── infrastructure/           ← Docker Compose（基础设施）
│   └── config/                   ← 生产环境配置模板
└── docs/                         ← 文档
    └── configuration.md          ← 环境变量参考
```

---

## 🧭 架构概览

```
┌─────────────────────────────────────────────────────────┐
│                     前端 (React)                         │
│  ┌────────────────┐  ┌──────────────┐  ┌────────────┐  │
│  │  客户聊天窗口   │  │  坐席管理后台 │  │  营销官网   │  │
│  └───────┬────────┘  └──────┬───────┘  └─────┬──────┘  │
└──────────┼──────────────────┼────────────────┼──────────┘
           │                  │                │
┌──────────┴──────────────────┴────────────────┴──────────┐
│               API 网关 (YARP 反向代理)                    │
│                  http://localhost:5233                    │
└──────────┬──────────────────┬────────────────┬──────────┘
           │                  │                │
┌──────────┴──────┐  ┌───────┴───────┐  ┌────┴──────────┐
│  认证与用户管理  │  │  对话与坐席     │  │  知识库与向量  │
│  Identity       │  │  Conversation  │  │  KnowledgeBase│
│  Teams          │  │  Agents        │  │  Embedding    │
│  Applications   │  │  SignalR       │  │  Qdrant       │
│  Ticket         │  │  Plugin System │  │  pgvector     │
└─────────────────┘  └───────────────┘  └───────────────┘
         │                   │                   │
         └───────────────────┼───────────────────┘
                             ▼
           ┌─────────────────────────────────────┐
           │       基础设施 (Docker)               │
           │  PostgreSQL · Redis · RabbitMQ       │
           │  Consul · Qdrant · Ollama            │
           └─────────────────────────────────────┘
```

### 核心技术栈

| 层 | 技术 |
|----|------|
| 后端框架 | .NET 8+, ASP.NET Core, EF Core |
| 前端框架 | React 18, TypeScript, TailwindCSS, Vite |
| AI 集成 | OpenAI 兼容 API, Ollama, LangChain 风格 Agent 框架 |
| 实时通信 | SignalR (WebSocket) |
| 服务间通信 | gRPC (内部), RabbitMQ (事件总线) |
| 向量检索 | pgvector + Qdrant |
| 服务治理 | Consul (注册与发现), YARP (网关) |

---

## 🔧 配置管理

所有敏感信息通过环境变量或 .NET User Secrets 注入，`appsettings.json` 中仅存储开发环境默认值。

**核心环境变量**（详见 [配置文档](docs/configuration.md)）：

| 变量 | 说明 | 开发默认值 |
|------|------|-----------|
| `AgentCompletion__ApiKey` | AI 对话模型 API Key | **必填** |
| `Embedding__ApiKey` | 向量嵌入 API Key | **必填** |
| `ConnectionStrings__DefaultConnection` | PostgreSQL 连接串 | `Host=localhost;Port=5432;...` |
| `Jwt__SecretKey` | JWT 签名密钥 | `dev-secret-key-...` |

```bash
# macOS / Linux 设置环境变量示例
export AgentCompletion__ApiKey="sk-xxx"
dotnet run
```

---

## ✨ 功能特性

- 🤖 **AI 智能对话** — 基于 Agent 架构，支持工具调用和技能编排
- 📚 **知识库管理** — 向量化语义搜索（pgvector + Qdrant）
- 🎫 **工单系统** — 完整的工单生命周期管理
- 👥 **多租户** — 团队、组织、应用多级管理
- 🔐 **认证授权** — JWT + OAuth (GitHub) + 邮箱登录
- 📊 **审计日志** — 全面的操作审计链路
- 🔌 **插件系统** — 可扩展的 Agent 工具和技能
- 🌐 **实时通信** — SignalR 驱动的实时对话
- 📱 **响应式 UI** — 适配桌面和移动端

---

## 📚 文档导航

| 文档 | 说明 |
|------|------|
| [系统架构](docs/architecture.md) | 微服务拓扑、通信模式、框架库 |
| [AI 坐席编排](docs/agent-orchestration.md) | 智能体框架、工具系统、技能系统 |
| [会话管理](docs/conversation.md) | 实时聊天、SignalR、消息路由、转人工 |
| [配置指南](docs/configuration.md) | 环境变量参考 |
| [README](README.md) | English documentation |

---

## 🤝 参与贡献

1. Fork 本仓库
2. 创建特性分支 (`git checkout -b feature/amazing-feature`)
3. 提交变更 (`git commit -m 'feat: add amazing feature'`)
4. 推送到分支 (`git push origin feature/amazing-feature`)
5. 提交 Pull Request

## 📄 许可证

[MIT](LICENSE) © 2026 mengtree
