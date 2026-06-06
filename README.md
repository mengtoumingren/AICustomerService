# AiService — AI-Powered Customer Service Platform

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A modern AI customer service platform built with .NET 8+ and React, featuring intelligent conversation management, knowledge base, multi-channel agent workspace, and comprehensive ticketing system.

> **🌐 中文用户？** 请阅读 [README.zh-CN.md](README.zh-CN.md) 获取中文文档。

> **⚠️ Note**: This is the open-source release. All sensitive values have been replaced with dev defaults or `${VAR}` placeholders. See [Configuration Guide](docs/configuration.md) for setup instructions.

---

## 🚀 Quick Start (5 minutes)

### Prerequisites

| Tool | Version | Purpose |
|------|---------|---------|
| [Docker](https://docker.com) | 24+ | Run infrastructure (PostgreSQL, Redis, etc.) |
| [.NET SDK](https://dotnet.microsoft.com/download) | 8.0 | Build & run the backend |
| [Node.js](https://nodejs.org) | 20+ | Build the frontend |
| [pnpm](https://pnpm.io) | 9+ | Frontend package manager |

### 1. Start Infrastructure

```bash
docker compose -f deploy/infrastructure/docker-compose.yml up -d
```

This starts PostgreSQL, Redis, RabbitMQ, Consul, and Qdrant — all listening on `127.0.0.1` only.

The `init.sql` script automatically creates 6 business databases and the `aiservice` user on first startup.

### 2. Configure AI API Keys

The app needs at least an AI model API key to work. Set it via **.NET User Secrets** (recommended for dev):

```bash
cd backend/AiService/hosts/AllInOne.Host
dotnet user-secrets init
dotnet user-secrets set "AgentCompletion:ApiKey" "sk-your-openai-compatible-api-key"
dotnet user-secrets set "Embedding:ApiKey" "sk-your-embedding-api-key"
```

**Default model config** (in `appsettings.json`):
- Chat: `OpenAICompatible` provider → `https://api.deepseek.com`
- Embedding: `Ollama` provider → `http://localhost:11434`

Override via User Secrets as needed:
```bash
dotnet user-secrets set "AgentCompletion:BaseUrl" "https://api.openai.com/v1"
dotnet user-secrets set "AgentCompletion:Model" "gpt-4o"
```

### 3. Run Backend (All-in-One mode)

The All-in-One host bundles all microservices into a single process — ideal for local development:

```bash
cd backend/AiService/hosts/AllInOne.Host
dotnet run
```

The gateway starts at **http://localhost:5233**.

### 4. Run Frontend

```bash
cd frontend/AiService
pnpm install
pnpm dev
```

The admin UI is at **http://localhost:5173**.

### 5. Verify

```bash
# Health check via API gateway
curl http://localhost:5233/identity-service/api/health

# Open the admin UI
open http://localhost:5173
```

---

## Architecture

```
┌─────────────────────────────────────────────────────┐
│                    Frontend (React)                   │
│  ┌─────────────┐  ┌──────────┐  ┌────────────────┐  │
│  │ Client Chat │  │ Admin UI │  │ Marketing Site │  │
│  └──────┬──────┘  └────┬─────┘  └───────┬────────┘  │
└─────────┼──────────────┼────────────────┼────────────┘
          │              │                │
┌─────────┴──────────────┴────────────────┴────────────┐
│             API Gateway (YARP Proxy)                  │
└─────────┬──────────────┬────────────────┬────────────┘
          │              │                │
┌─────────┴────┐  ┌──────┴───────┐  ┌────┴────────────┐
│ Identity &   │  │ Conversation │  │ Knowledge Base  │
│ Auth Service │  │ & Agent      │  │ & Embedding     │
├──────────────┤  ├──────────────┤  ├─────────────────┤
│ Applications │  │ Teams        │  │ Audit Log       │
│ Ticket Mgmt  │  │ Portal      │  │ AI Agent Host   │
└──────────────┘  └──────────────┘  └─────────────────┘
```

## Tech Stack

- **Backend**: .NET 8+, ASP.NET Core, Entity Framework Core
- **Frontend**: React 18, TypeScript, TailwindCSS, Vite
- **AI**: OpenAI-compatible API, Ollama, LangChain-inspired agent framework
- **Infrastructure**: PostgreSQL (pgvector), Redis, RabbitMQ, Consul, Qdrant
- **Communication**: gRPC (service-to-service), RabbitMQ (event bus), SignalR (real-time), YARP (gateway)

## Project Structure

```
├── backend/AiService/
│   ├── hosts/                     # Application hosts (entry points)
│   │   ├── AllInOne.Host         # All services in one process (dev)
│   │   ├── Frontend.Host         # SPA hosting service
│   ├── services/                  # Microservices
│   │   ├── Identity.Host         # Authentication & user management
│   │   ├── Conversation.Host     # Chat & conversation management
│   │   ├── Agents.Host           # AI agent orchestration
│   │   ├── KnowledgeBase.Host    # Knowledge base & vector search
│   │   ├── Applications.Host     # Application management
│   │   ├── Teams.Host           # Team & organization management
│   │   ├── Ticket.Host          # Ticketing system
│   │   ├── Auditlog.Host        # Audit logging
│   │   ├── Portal.Host          # Landing portal
│   ├── gateway/                   # API Gateway (YARP)
│   ├── frameworks/                # Shared framework libraries
│   └── AiService.sln
├── frontend/AiService/
│   ├── apps/
│   │   ├── app                   # Main admin application
│   │   └── marketing             # Marketing website
│   └── packages/                  # Shared packages (UI, config, utils)
├── deploy/                        # Deployment configurations
│   ├── infrastructure/           # Docker Compose for services
│   ├── config/                   # Production config templates
│   ├── systemd/                  # Systemd service files
│   └── nginx/                    # Nginx configuration
└── docs/                          # Documentation
```

## Features

- 🤖 **AI-Powered Conversations**: Intelligent agent with tool-use capabilities
- 📚 **Knowledge Base**: Vector-based search with pgvector/Qdrant
- 🎫 **Ticket Management**: Full ticketing system with workflow
- 👥 **Multi-tenant**: Team and organization management
- 🔐 **Authentication**: JWT + OAuth (GitHub) + Email
- 📊 **Audit Logging**: Comprehensive audit trail
- 🔌 **Plugin System**: Extensible agent tools and skills
- 🌐 **Real-time**: SignalR-powered live chat
- 📱 **Responsive UI**: Mobile-friendly design

## Configuration

All sensitive configuration is managed through environment variables.
See **[Configuration Guide](docs/configuration.md)** for the complete reference.

## Documentation

| Document | Description |
|----------|-------------|
| [Architecture](docs/architecture.md) | System architecture, services topology, communication patterns |
| [Agent Orchestration](docs/agent-orchestration.md) | AI agent framework, tool system, skills, LLM integration |
| [Conversation Management](docs/conversation.md) | Real-time chat, SignalR, message routing, human handoff |
| [Configuration Guide](docs/configuration.md) | Environment variables and .NET User Secrets reference |
| [README.zh-CN.md](README.zh-CN.md) | 中文文档（含快速开始）|

## License

[MIT](LICENSE) © 2026 mengtree
