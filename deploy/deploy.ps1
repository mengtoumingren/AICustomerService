# =============================================================================
# AiService — Windows PowerShell 部署脚本
# 在 Windows 本地发布 .NET 项目，通过 SSH 上传到 Linux 服务器并重启服务。
#
# 前置条件:
#   1. 安装 .NET SDK 8.0 和 10.0 (https://dotnet.microsoft.com/download)
#   2. Windows OpenSSH 客户端 (Windows 10/11 自带，或"添加可选功能"安装)
#   3. 目标 Linux 服务器已运行 setup.sh 完成初始化
#
# 用法:
#   .\deploy.ps1 -RemoteHost "user@192.168.1.100"             # 发布并远程部署（密码或密钥登录）
#   .\deploy.ps1 -RemoteHost "user@192.168.1.100" -Port 2222  # 指定 SSH 端口
#   .\deploy.ps1 -RemoteHost "user@192.168.1.100" -IdentityFile "C:\Users\me\.ssh\id_rsa"  # 密钥登录
#   .\deploy.ps1 -PublishOnly                            # 仅发布到本地目录
#   .\deploy.ps1 -RemoteHost "user@192.168.1.100" -SkipPortal  # 跳过 Portal (net10.0)
#   .\deploy.ps1 -RemoteHost "user@192.168.1.100" -ShowDetails # 输出详细日志
# =============================================================================

param(
    [Parameter(Mandatory = $false)]
    [string]$RemoteHost = "root@47.238.255.40",

    [Parameter(Mandatory = $false)]
    [int]$Port = 22,

    [Parameter(Mandatory = $false)]
    [string]$IdentityFile = "",

    [Parameter(Mandatory = $false)]
    [switch]$PublishOnly = $false,

    [Parameter(Mandatory = $false)]
    [switch]$SkipPortal = $false,

    [Parameter(Mandatory = $false)]
    [switch]$ShowDetails = $false
)

# ── 颜色输出函数 ──
$HostColor = "Green"
$WarnColor = "Yellow"
$ErrorColor = "Red"
$InfoColor = "Cyan"

function Write-HostColor($msg, $color) {
    if ($ShowDetails -or $color -ne $InfoColor) {
        Write-Host $msg -ForegroundColor $color
    } else {
        Write-Host $msg -ForegroundColor $color
    }
}

function Write-Info($msg)   { Write-Host "[INFO] $msg" -ForegroundColor $HostColor }
function Write-Warn($msg)   { Write-Host "[WARN] $msg" -ForegroundColor $WarnColor }
function Write-Error($msg)  { Write-Host "[ERROR] $msg" -ForegroundColor $ErrorColor; exit 1 }
function Write-Step($msg)   { Write-Host "`n=== $msg ===" -ForegroundColor $InfoColor }
function Write-Debug($msg)  { if ($ShowDetails) { Write-Host "[DEBUG] $msg" -ForegroundColor DarkGray } }

# ── 路径设置 ──
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectRoot = Split-Path -Parent $ScriptDir
$BackendDir = Join-Path $ProjectRoot "backend\AiService"
$SystemdDir = Join-Path $ScriptDir "systemd"
$ConfigDir  = Join-Path $ScriptDir "config"

$Timestamp = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$BuildDir  = Join-Path $env:TEMP "aiservice-build-$Timestamp"

# ── Host 项目清单 ──
$Hosts = @(
    @{ Csproj = "gateway/APIGateway/APIGateway.csproj";         Name = "gateway";        Tfm = "net8.0" }
    @{ Csproj = "services/Identity.Host/Identity.Host.csproj";    Name = "identity";       Tfm = "net8.0" }
    @{ Csproj = "services/Teams.Host/Teams.Host.csproj";          Name = "teams";          Tfm = "net8.0" }
    @{ Csproj = "services/Applications.Host/Applications.Host.csproj"; Name = "applications"; Tfm = "net8.0" }
    @{ Csproj = "services/KnowledgeBase.Host/KnowledgeBase.Host.csproj"; Name = "knowledgebase"; Tfm = "net8.0" }
    @{ Csproj = "services/Agents.Host/Agents.Host.csproj";        Name = "agents";         Tfm = "net8.0" }
    @{ Csproj = "services/Conversation.Host/Conversation.Host.csproj"; Name = "conversation"; Tfm = "net8.0" }
    @{ Csproj = "services/Portal.Host/Portal.Host.csproj";        Name = "portal";         Tfm = "net10.0" }
)

# ── 远程部署配置 ──
$RemoteBase = "/opt/aiservice"
$RemoteSystemdDir = "/etc/systemd/system"
$Services = @("identity", "teams", "applications", "knowledgebase", "agents", "conversation", "portal", "gateway")

# ── SSH 参数（直接命令行调用，支持密码交互） ──
$SshArgs = @("-o", "StrictHostKeyChecking=accept-new", "-o", "ConnectTimeout=10")
if ($Port -ne 22) {
    $SshArgs += @("-p", $Port.ToString())
}
if ($IdentityFile -ne "") {
    if (-not (Test-Path $IdentityFile)) {
        Write-Error "SSH 密钥文件不存在: $IdentityFile"
    }
    $SshArgs += @("-i", $IdentityFile)
}

function Invoke-Ssh($cmd) {
    $allArgs = $SshArgs + @($RemoteHost, $cmd)
    & "ssh" $allArgs 2>&1 | ForEach-Object { Write-Host $_ }
    return $LASTEXITCODE
}

function Invoke-Scp($localPath, $remotePath) {
    $allArgs = $SshArgs + @("-r", $localPath, "${RemoteHost}:${remotePath}")
    Write-Debug "scp $localPath -> ${RemoteHost}:${remotePath}"
    & "scp" $allArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Error "SCP 传输失败: $localPath -> ${remotePath} (exit code: $LASTEXITCODE)"
    }
}

# ═══════════════════════════════════════════════════════════════
# 1. 发布后端 .NET 项目
# ═══════════════════════════════════════════════════════════════
Write-Step "1/4 发布后端 .NET 项目"

$total = $Hosts.Count
$count = 0
$failed = 0

New-Item -ItemType Directory -Force -Path $BuildDir | Out-Null
Write-Info "构建目录: $BuildDir"

foreach ($h in $Hosts) {
    $count++
    $csproj = Join-Path $BackendDir $h.Csproj
    $name   = $h.Name
    $tfm    = $h.Tfm
    $target = Join-Path $BuildDir $name

    if (-not (Test-Path $csproj)) {
        Write-Warn "  跳过 $name — 项目文件不存在: $csproj"
        $failed++
        continue
    }

    if ($SkipPortal -and $name -eq "portal") {
        Write-Warn "  跳过 $name (--SkipPortal)"
        continue
    }

    Write-Info "[$count/$total] 发布 $name ($tfm)..."

    $publishArgs = @(
        "publish", "`"$csproj`"",
        "--configuration", "Release",
        "--framework", $tfm,
        "--output", "`"$target`"",
        "--self-contained", "false",
        "-p:EnvironmentName=Production",
        "-p:DebugType=none",
        "-p:GenerateDocumentationFile=false"
    )

    try {
        $output = & "dotnet" $publishArgs 2>&1
        if ($LASTEXITCODE -ne 0) {
            Write-Warn "  x $name 发布失败"
            $output | ForEach-Object { Write-Debug "    $_" }
            $failed++
            continue
        }
    } catch {
        Write-Warn "  x $name 发布异常: $_"
        $failed++
        continue
    }

    # 清理 .pdb 和 .xml 文件
    Get-ChildItem $target -Filter "*.pdb" -ErrorAction SilentlyContinue | Remove-Item -Force
    Get-ChildItem $target -Filter "*.xml" -ErrorAction SilentlyContinue | Remove-Item -Force

    $size = "{0:N2}" -f ((Get-ChildItem $target -Recurse | Measure-Object Length -Sum).Sum / 1MB)
    Write-Info "  v $name 发布完成 ($size MB)"
}

if ($failed -eq $total) {
    Write-Error "所有项目发布失败，终止部署。"
}

Write-Info "后端发布完成: $($count - $failed) 成功, $failed 失败"

# ═══════════════════════════════════════════════════════════════
# 2. 拷贝 systemd 单元文件和配置文件
# ═══════════════════════════════════════════════════════════════
Write-Step "2/4 拷贝 systemd 单元文件和配置"

foreach ($name in $Services) {
    $svcDir = Join-Path $BuildDir $name
    if (-not (Test-Path $svcDir)) { continue }

    $systemdFile = Join-Path $SystemdDir "aiservice-$name.service"
    if (Test-Path $systemdFile) {
        Copy-Item $systemdFile (Join-Path $svcDir "aiservice-$name.service")
        Write-Debug "  拷贝 systemd: aiservice-$name.service -> $name/"
    } else {
        Write-Warn "  systemd 文件不存在: $systemdFile"
    }
}

$configFile = Join-Path $ConfigDir "appsettings.Production.json"
if (Test-Path $configFile) {
    Copy-Item $configFile (Join-Path $BuildDir "appsettings.Production.json")
    Write-Info "  拷贝生产配置: appsettings.Production.json"
} else {
    Write-Warn "  生产配置文件不存在: $configFile"
}

# ═══════════════════════════════════════════════════════════════
# 3. 上传到远程 Linux 服务器 (SSH)
# ═══════════════════════════════════════════════════════════════
if ($PublishOnly) {
    Write-Step "3/4 跳过 (仅发布模式)"
    Write-Info "构建产物目录: $BuildDir"
    Write-Info "请手动通过 SCP 上传各目录到服务器:"
    foreach ($name in $Services) {
        $svcDir = Join-Path $BuildDir $name
        if (Test-Path $svcDir) {
            Write-Info "    scp -r $svcDir user@host:/opt/aiservice/$name/"
        }
    }
} elseif ($RemoteHost -eq "") {
    Write-Error "请指定目标服务器: .\deploy.ps1 -RemoteHost `"user@server`"`n或者使用 -PublishOnly 仅发布到本地。"
} else {
    Write-Step "3/4 上传到远程服务器 $RemoteHost"

    # 检查 SSH 连接
    Write-Info "  检查 SSH 连接..."
    $sshOk = Invoke-Ssh "echo OK"
    if ($sshOk -ne 0) {
        Write-Error "SSH 连接失败，请检查: 1) 网络连通性 2) 主机地址 3) SSH 认证配置"
    }
    Write-Info "  SSH 连接成功"

    # 上传每个服务目录
    foreach ($name in $Services) {
        $svcDir = Join-Path $BuildDir $name
        if (-not (Test-Path $svcDir)) {
            Write-Warn "  跳过 $name — 构建产物不存在"
            continue
        }

        Write-Info "  上传 $name ..."
        $remotePath = "$RemoteBase/$name/"
        # 先确保远程目录存在
        $null = Invoke-Ssh "mkdir -p $remotePath"
        Invoke-Scp "$svcDir\*" $remotePath
    }

    # 上传 systemd 单元文件到远程 systemd 目录
    Write-Info "  上传 systemd 单元文件..."
    foreach ($name in $Services) {
        $localSvcFile = Join-Path $BuildDir "$name\aiservice-$name.service"
        if (Test-Path $localSvcFile) {
            Invoke-Scp $localSvcFile "$RemoteSystemdDir/aiservice-$name.service"
        }
    }

    # 上传生产配置
    $localConfig = Join-Path $BuildDir "appsettings.Production.json"
    if (Test-Path $localConfig) {
        $null = Invoke-Ssh "mkdir -p /etc/aiservice"
        Invoke-Scp $localConfig "/etc/aiservice/appsettings.Production.json"
    }

    # ═════════════════════════════════════════════════════════
    # 4. 远程重启服务
    # ═════════════════════════════════════════════════════════
    Write-Step "4/4 重启远程服务"

    Write-Info "  执行 systemctl daemon-reload..."
    Invoke-Ssh "systemctl daemon-reload"

    # 按依赖顺序重启：identity -> teams -> applications -> knowledgebase -> agents -> conversation -> portal -> gateway
    foreach ($name in $Services) {
        Write-Info "  重启 aiservice-$name ..."
        $exitCode = Invoke-Ssh "systemctl enable aiservice-$name 2>/dev/null; systemctl restart aiservice-$name"
        if ($exitCode -ne 0) {
            Write-Warn "  aiservice-$name 重启失败 (exit code: $exitCode)"
        }
    }

    Write-Info "  重启 nginx ..."
    Invoke-Ssh "systemctl reload nginx 2>/dev/null || systemctl restart nginx || true"
}

# ═══════════════════════════════════════════════════════════════
# 完成
# ═══════════════════════════════════════════════════════════════
Write-Step "部署完成"

if (-not $PublishOnly -and $RemoteHost -ne "") {
    Write-Info "所有服务已部署并重启。"
    Write-Info "  SSH 到服务器查看状态: ssh $RemoteHost"
    Write-Info "  查看服务状态: systemctl status aiservice-{gateway,identity,...}"
    Write-Info "  查看日志: journalctl -u aiservice-gateway -f"
}

Write-Info "构建产物: $BuildDir"
Write-Info "如需清理，可手动删除: Remove-Item -Recurse -Force '$BuildDir'"
