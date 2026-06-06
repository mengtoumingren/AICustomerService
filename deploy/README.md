# AiService 部署文档

## 架构概览

```
                        ┌──────────────┐
                        │   Nginx      │  (80/443)
                        │  (HTTPS)     │
                        └──────┬───────┘
                               │
              ┌────────────────┼────────────────────┐
              │                │                     │
     aiservice.example.com    app.aiservice...    portal.aiservice...
     ┌─────────▼──────┐  ┌─────▼─────────┐  ┌─────▼─────────┐
     │ Marketing SPA  │  │   App SPA     │  │ Portal (MVC)  │
     │ (静态文件)      │  │  (静态文件)    │  │ :5195         │
     └────────────────┘  └───────┬───────┘  └────────────────┘
                                 │
                     ┌───────────▼───────────┐
                     │  API Gateway (:5233)  │
                     │  (YARP 反向代理)      │
                     └───┬───┬───┬───┬───┬──┘
                         │   │   │   │   │
          ┌──────────────┼───┼───┼───┼───┼──────────────┐
          │              │   │   │   │   │              │
    ┌─────▼──┐  ┌───▼──┐┌─▼──┐┌─▼──┐┌─▼──┐┌──────▼──┐
    │Identity│  │Teams ││App ││KB  ││Agnt││Conversat│
    │:5271   │  │:5272 ││:5273││:5274││:5275││:5276    │
    └────────┘  └──────┘└─────┘└─────┘└─────┘└─────────┘
```

### 外部依赖
| 服务 | 端口 | 用途 |
|------|------|------|
| PostgreSQL | 5432 | 主数据库 (6 个数据库实例) |
| Redis | 6379 | 缓存、分布式状态、SignalR 背板 |
| RabbitMQ | 5672 | 事件总线 (服务间异步通信) |
| Consul | 8500 | 服务注册与发现、健康检查 |
| Qdrant | 6333 | 向量数据库 (知识库语义搜索) |
| Ollama | 11434 | 本地 Embedding 生成 |

---

## 快速开始

### 1. 系统初始化 (仅首次)

```bash
# 在目标 Debian 服务器上以 root 运行
sudo bash deploy/setup.sh
```

此脚本会自动:
- 安装系统依赖 (nginx, postgresql, redis, rabbitmq)
- 安装 .NET SDK 8.0、Node.js、pnpm
- 安装 Qdrant 向量数据库
- 创建 `aiservice` 系统用户
- 创建部署目录 (`/opt/aiservice/*`, `/var/www/aiservice/*`)
- 初始化 PostgreSQL 数据库和用户
- 配置 Redis / RabbitMQ
- 安装 systemd 单元文件
- 安装 nginx 配置模板
- 生成自签名 SSL 证书 (占位)

### 2. 配置域名和 SSL

编辑 `/etc/nginx/sites-available/aiservice.conf`，将 `server_name` 改为你的实际域名：

```nginx
server_name your-domain.com app.your-domain.com portal.your-domain.com;
```

生产环境建议使用 Let's Encrypt 获取 SSL 证书：

```bash
apt-get install -y certbot python3-certbot-nginx
certbot --nginx -d your-domain.com -d app.your-domain.com
```

### 3. 配置环境变量

创建 `/etc/aiservice/env` 文件，填入生产环境的敏感信息：

```bash
# /etc/aiservice/env
DB_PASSWORD=your_strong_db_password
REDIS_PASSWORD=your_redis_password
RABBITMQ_PASSWORD=your_rabbitmq_password
JWT_SECRET=your_jwt_secret_at_least_32_chars
SMTP_HOST=smtp.your-email.com
SMTP_USER=noreply@your-domain.com
SMTP_PASSWORD=your_smtp_password
SMTP_FROM=noreply@your-domain.com
OPENAI_API_KEY=sk-your-api-key
```

### 4. 构建并部署

```bash
# 方式一: 在构建服务器上构建，远程部署到目标机
./deploy.sh --host deploy@your-server.com

# 方式二: 直接在目标机上构建部署
./deploy.sh

# 方式三: 仅构建，手动部署
./deploy.sh --publish-only
# 产物在 /tmp/aiservice-build-*/ 下
```

### 5. 管理服务

```bash
# 查看所有服务状态
systemctl status "aiservice-*"

# 启动/停止/重启单个服务
systemctl restart aiservice-gateway

# 查看日志
journalctl -u aiservice-identity -f
journalctl -u aiservice-agents -f --since "10 min ago"

# 按依赖顺序启动全部服务
for svc in identity teams applications knowledgebase agents conversation portal gateway; do
    systemctl start "aiservice-$svc"
done
```

---

## 服务清单

| Systemd 单元 | 监听端口 | 依赖 |
|-------------|---------|------|
| `aiservice-identity` | 127.0.0.1:5271 | PostgreSQL, Redis, Consul |
| `aiservice-teams` | 127.0.0.1:5272 | PostgreSQL, Redis, Consul |
| `aiservice-applications` | 127.0.0.1:5273 | PostgreSQL, Redis, Consul |
| `aiservice-knowledgebase` | 127.0.0.1:5274 | PostgreSQL, Redis, Consul, Qdrant |
| `aiservice-agents` | 127.0.0.1:5275 | PostgreSQL, Redis, Consul, RabbitMQ |
| `aiservice-conversation` | 127.0.0.1:5276 | PostgreSQL, Redis, Consul, RabbitMQ |
| `aiservice-portal` | 127.0.0.1:5195 | Redis, Consul |
| `aiservice-gateway` | 127.0.0.1:5233 | 所有后端服务, Consul |

> 所有后端服务仅监听 `127.0.0.1`，不直接暴露到公网。  
> Nginx 作为统一入口处理 HTTPS 和反向代理。

---

## Nginx 路由规则

| 域名 | 用途 | 后端 |
|------|------|------|
| `aiservice.example.com/` | 营销首页 (Marketing SPA) | 静态文件: `/var/www/aiservice/marketing/` |
| `aiservice.example.com/*-service/*` | API 代理 | `→ Gateway :5233` |
| `app.aiservice.example.com/` | 管理后台 (App SPA) | 静态文件: `/var/www/aiservice/app/` |
| `app.aiservice.example.com/*-service/*` | API 代理 | `→ Gateway :5233` |
| `portal.aiservice.example.com/` | Demo 门户 | `→ Portal.Host :5195` |

### SignalR WebSocket

聊天功能使用 SignalR，需 WebSocket 支持。Nginx 配置已包含 `Upgrade` 头处理：

```
/conversation-service/hubs/* → WebSocket 升级 → Gateway :5233
```

---

## EF Core 数据库迁移

首次部署或模型变更后需要执行迁移：

```bash
# 方式一: 每个服务自身包含迁移逻辑 (自动应用)
# 检查 Program.cs 中是否有 app.MigrateDatabase<T>() 或类似调用
# 如有，服务启动时自动执行迁移

# 方式二: 手动执行 (需安装 dotnet-ef 工具)
dotnet tool install --global dotnet-ef

cd backend/AiService/services/Identity.Host
dotnet ef database update --connection "Host=127.0.0.1;Database=aiservice_identity;Username=aiservice;Password=xxx"

# 其他数据库同理
```

---

## 注意事项

### Portal.Host
- 目标框架为 `net10.0`，需要额外安装 .NET 10 SDK/Runtime
- 若 .NET 10 不可用，可降级到 `net8.0` 并修复兼容性问题

### 生产安全
- **切勿**将 `appsettings.json` 中的开发密钥/密码用于生产环境
- 生产环境敏感信息通过环境变量传入 (参考 `/etc/aiservice/env`)
- 建议配置防火墙，仅暴露 80/443 端口

### 监控
- 所有服务日志通过 journald 收集: `journalctl -u aiservice-*`
- OpenTelemetry 已集成，可配置导出到 Jaeger 或 Grafana Tempo
- Consul Health Check 每 10 秒检测服务状态

### 备份
```bash
# PostgreSQL 备份
pg_dump -U aiservice aiservice_identity > /backup/identity_$(date +%Y%m%d).sql

# 自动备份建议配置 cron 任务
```

---

## 目录结构

```
/opt/aiservice/          # 后端服务二进制
├── gateway/
├── identity/
├── teams/
├── applications/
├── knowledgebase/
├── agents/
├── conversation/
└── portal/

/var/www/aiservice/      # 前端静态文件
├── marketing/
└── app/

/etc/aiservice/          # 生产配置覆盖
├── env                  # 环境变量 (敏感信息)
└── appsettings.Production.json

/var/log/aiservice/      # 应用日志 (如有文件日志)

/etc/nginx/
└── sites-available/
    └── aiservice.conf   # Nginx 站点配置
```
