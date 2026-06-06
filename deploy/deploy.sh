#!/usr/bin/env bash
set -euo pipefail

# =============================================================================
# AiService — 构建 & 部署脚本
# 在构建服务器或本地运行，产物会部署到目标 Debian 服务器
#
# 用法:
#   ./deploy.sh                    # 构建并部署到本地
#   ./deploy.sh --publish-only     # 仅发布，不部署
#   ./deploy.sh --host USER@HOST   # 构建并远程部署
# =============================================================================

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

RED='\033[0;31m'; GREEN='\033[0;32m'; YELLOW='\033[1;33m'; NC='\033[0m'
info()  { echo -e "${GREEN}[INFO]${NC} $*"; }
warn()  { echo -e "${YELLOW}[WARN]${NC} $*"; }
error() { echo -e "${RED}[ERROR]${NC} $*"; exit 1; }

PUBLISH_ONLY=false
REMOTE_HOST=""
while [[ $# -gt 0 ]]; do
    case "$1" in
        --publish-only) PUBLISH_ONLY=true; shift ;;
        --host) REMOTE_HOST="$2"; shift 2 ;;
        *) error "未知参数: $1" ;;
    esac
done

BUILD_DIR="/tmp/aiservice-build-$(date +%s)"
mkdir -p "$BUILD_DIR"

# ──────────────────────────────────────────────────────
# 1. 构建后端 (.NET)
# ──────────────────────────────────────────────────────
info ">>> 构建后端服务..."

BACKEND_DIR="$PROJECT_ROOT/backend/AiService"

dotnet_publish() {
    local project="$1"
    local output="$2"
    local tfm="$3"
    info "  发布 $project ($tfm)..."
    dotnet publish "$BACKEND_DIR/$project" \
        --configuration Release \
        --framework "$tfm" \
        --output "$BUILD_DIR/$output" \
        --self-contained false \
        -p:EnvironmentName=Production
}

dotnet_publish "gateway/APIGateway/APIGateway.csproj"          "gateway"         "net8.0"
dotnet_publish "services/Identity.Host/Identity.Host.csproj"    "identity"        "net8.0"
dotnet_publish "services/Teams.Host/Teams.Host.csproj"          "teams"           "net8.0"
dotnet_publish "services/Applications.Host/Applications.Host.csproj" "applications" "net8.0"
dotnet_publish "services/KnowledgeBase.Host/KnowledgeBase.Host.csproj" "knowledgebase" "net8.0"
dotnet_publish "services/Agents.Host/Agents.Host.csproj"        "agents"          "net8.0"
dotnet_publish "services/Conversation.Host/Conversation.Host.csproj" "conversation" "net8.0"
dotnet_publish "services/Portal.Host/Portal.Host.csproj"        "portal"          "net10.0"

# ──────────────────────────────────────────────────────
# 2. 构建前端 (Vite + pnpm)
# ──────────────────────────────────────────────────────
info ">>> 构建前端应用..."

FRONTEND_DIR="$PROJECT_ROOT/frontend/AiService"
cd "$FRONTEND_DIR"

pnpm install --frozen-lockfile 2>/dev/null || pnpm install

info "  构建 marketing..."
pnpm --filter @aiservice/marketing run build
cp -r "$FRONTEND_DIR/apps/marketing/dist" "$BUILD_DIR/marketing"

info "  构建 app..."
pnpm --filter @aiservice/app run build
cp -r "$FRONTEND_DIR/apps/app/dist" "$BUILD_DIR/app"

# ──────────────────────────────────────────────────────
# 3. 拷贝生产配置文件
# ──────────────────────────────────────────────────────
info ">>> 拷贝生产配置..."
for svc in gateway identity teams applications knowledgebase agents conversation portal; do
    mkdir -p "$BUILD_DIR/$svc/config"
done
cp "$SCRIPT_DIR/config/appsettings.Production.json" "$BUILD_DIR/appsettings.Production.json"

# ──────────────────────────────────────────────────────
# 4. 部署
# ──────────────────────────────────────────────────────
if [ "$PUBLISH_ONLY" = true ]; then
    info ">>> 仅发布模式，产物在: $BUILD_DIR"
    echo "构建产物路径: $BUILD_DIR"
    echo "请手动将各目录复制到目标服务器:"
    echo "  /opt/aiservice/{gateway,identity,teams,applications,knowledgebase,agents,conversation,portal}/"
    echo "  /var/www/aiservice/{marketing,app}/"
    exit 0
fi

if [ -n "$REMOTE_HOST" ]; then
    info ">>> 远程部署到 $REMOTE_HOST ..."

    # 远程部署后端
    for svc in gateway identity teams applications knowledgebase agents conversation portal; do
        info "  上传 $svc ..."
        rsync -az --delete "$BUILD_DIR/$svc/" "$REMOTE_HOST:/opt/aiservice/$svc/"
    done

    # 远程部署前端
    info "  上传 前端静态资源 ..."
    rsync -az --delete "$BUILD_DIR/marketing/" "$REMOTE_HOST:/var/www/aiservice/marketing/"
    rsync -az --delete "$BUILD_DIR/app/" "$REMOTE_HOST:/var/www/aiservice/app/"

    # 远程重启服务
    info ">>> 重启远程服务..."
    ssh "$REMOTE_HOST" "systemctl daemon-reload && \
        systemctl restart aiservice-identity aiservice-teams aiservice-applications \
            aiservice-knowledgebase aiservice-agents aiservice-conversation \
            aiservice-portal aiservice-gateway && \
        systemctl reload nginx || true"
else
    info ">>> 本地部署..."

    for svc in gateway identity teams applications knowledgebase agents conversation portal; do
        info "  部署 $svc ..."
        rsync -az --delete "$BUILD_DIR/$svc/" "/opt/aiservice/$svc/"
        chown -R aiservice:aiservice "/opt/aiservice/$svc"
    done

    info "  部署前端静态资源..."
    rsync -az --delete "$BUILD_DIR/marketing/" "/var/www/aiservice/marketing/"
    rsync -az --delete "$BUILD_DIR/app/" "/var/www/aiservice/app/"
    chown -R www-data:www-data /var/www/aiservice

    # 重启服务 (按依赖顺序)
    info ">>> 重启服务..."
    systemctl daemon-reload
    for svc in identity teams applications knowledgebase agents conversation portal gateway; do
        systemctl enable "aiservice-$svc" 2>/dev/null || true
        systemctl restart "aiservice-$svc" || warn "  aiservice-$svc 重启失败"
    done
    systemctl reload nginx || systemctl restart nginx || true
fi

info "${GREEN}========================================${NC}"
info "${GREEN}  部署完成!${NC}"
info "${GREEN}========================================${NC}"

# 清理
rm -rf "$BUILD_DIR"
