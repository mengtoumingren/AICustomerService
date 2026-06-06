# Host 启动说明

本目录用于整理 `backend/AiService/services` 下各个 Host 服务，以及 `backend/AiService/gateway/APIGateway` 的本地启动命令，方便在开发环境快速拉起后端服务。

## 建议启动方式

默认建议使用 `http` 启动配置，优点是：

- 本地联调时不依赖开发证书。
- 命令更短，启动更直接。
- 各服务的 `launchSettings.json` 已经定义好固定端口。

统一命令格式：

```powershell
dotnet run --project backend/AiService/services/<HostName>/<HostName>.csproj --launch-profile http
```

## 各 Host 启动命令

0. APIGateway

```powershell
dotnet run --project backend/AiService/gateway/APIGateway/APIGateway.csproj --launch-profile http
```

HTTP 地址：`http://localhost:5233`

1. Identity.Host

```powershell
dotnet run --project backend/AiService/services/Identity.Host/Identity.Host.csproj --launch-profile http
```

HTTP 地址：`http://localhost:5271`

2. Teams.Host

```powershell
dotnet run --project backend/AiService/services/Teams.Host/Teams.Host.csproj --launch-profile http
```

HTTP 地址：`http://localhost:5272`

3. Applications.Host

```powershell
dotnet run --project backend/AiService/services/Applications.Host/Applications.Host.csproj --launch-profile http
```

HTTP 地址：`http://localhost:5273`

4. KnowledgeBase.Host

```powershell
dotnet run --project backend/AiService/services/KnowledgeBase.Host/KnowledgeBase.Host.csproj --launch-profile http
```

HTTP 地址：`http://localhost:5274`

5. Agents.Host

```powershell
dotnet run --project backend/AiService/services/Agents.Host/Agents.Host.csproj --launch-profile http
```

HTTP 地址：`http://localhost:5275`

6. Conversation.Host

```powershell
dotnet run --project backend/AiService/services/Conversation.Host/Conversation.Host.csproj --launch-profile http
```

HTTP 地址：`http://localhost:5276`

7. Portal.Host

```powershell
dotnet run --project backend/AiService/services/Portal.Host/Portal.Host.csproj --launch-profile http
```

HTTP 地址：`http://localhost:5195`

## 建议启动顺序

如果要整套联调，建议按下面顺序启动：

1. `Identity.Host`
2. `Teams.Host`
3. `Applications.Host`
4. `KnowledgeBase.Host`
5. `Agents.Host`
6. `Conversation.Host`
7. `Portal.Host`
8. `APIGateway`

这样做的目的是先启动基础身份与应用侧服务，再启动会依赖应用信息、会话信息或聚合页面的 Host，最后再启动网关统一对外转发。

## 快速启动脚本

本目录同时提供两种启动方式：

### 1. 直接双击的 .cmd 文件

如果你希望在资源管理器里直接打开，可以双击对应的 `.cmd` 文件。每个文件都会自动调用 `start-host.ps1`，并在新的 PowerShell 窗口中启动对应 Host。

每个新打开的控制台窗口都会自动设置标题，格式为：`<HostName> [http]` 或 `<HostName> [https]`，方便你快速区分当前窗口对应哪个 Host。

已提供：

1. `start-api-gateway.cmd`
2. `start-identity-host.cmd`
3. `start-teams-host.cmd`
4. `start-applications-host.cmd`
5. `start-knowledgebase-host.cmd`
6. `start-agents-host.cmd`
7. `start-conversation-host.cmd`
8. `start-portal-host.cmd`
9. `start-all-hosts.cmd`

说明：

- 双击单个 `.cmd`：启动对应 Host。
- 双击 `start-all-hosts.cmd`：按建议顺序启动全部 Host。

### 2. PowerShell 脚本

如果你希望走命令行方式，或需要 `PrintOnly`、`https` 等参数，再使用下面两个 PowerShell 脚本：

1. `start-host.ps1`
用途：启动单个 Host，或仅输出该 Host 的启动命令。

示例：

```powershell
pwsh -File backend/AiService/services/setups/start-host.ps1 -HostName Conversation.Host
```

上面这条命令拉起的新窗口标题会显示为：`Conversation.Host [http]`

仅输出命令，不实际启动：

```powershell
pwsh -File backend/AiService/services/setups/start-host.ps1 -HostName Conversation.Host -PrintOnly
```

如果要启动网关：

```powershell
pwsh -File backend/AiService/services/setups/start-host.ps1 -HostName APIGateway
```

2. `start-all-hosts.ps1`
用途：按建议顺序批量启动所有 Host，或仅输出全部启动命令。

示例：

```powershell
pwsh -File backend/AiService/services/setups/start-all-hosts.ps1
```

仅输出命令，不实际启动：

```powershell
pwsh -File backend/AiService/services/setups/start-all-hosts.ps1 -PrintOnly
```

## 说明

- 本目录已覆盖 `services` 下的 Host 服务，以及 `gateway/APIGateway`。
- 如果你希望后续把网关、前端、数据库、消息队列一起整理成一键联调脚本，可以在此目录继续补第二阶段的 `start-dev-stack.ps1`。
- `.cmd` 文件适合直接双击；`.ps1` 文件适合命令行传参和扩展。
- 控制台标题由 `start-host.ps1` 统一设置，所以无论你双击 `.cmd` 还是命令行调用 `.ps1`，标题格式都会保持一致。