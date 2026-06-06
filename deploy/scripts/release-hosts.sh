#!/usr/bin/env bash
set -euo pipefail

# =============================================================================
# AiService — 一键 Release 构建所有后端 Host 项目
# 用法:
#   ./scripts/release-hosts.sh                    # 全部发布到默认目录
#   ./scripts/release-hosts.sh --output ./release # 指定输出目录
#   ./scripts/release-hosts.sh --list-only        # 只列出项目，不构建
#   ./scripts/release-hosts.sh --skip-portal      # 跳过 Portal.Host (net10.0)
# =============================================================================

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
BACKEND_DIR="$PROJECT_ROOT/backend/AiService"

RED='\033[0;31m'; GREEN='\033[0;32m'; YELLOW='\033[1;33m'; NC='\033[0m'
info()  { echo -e "${GREEN}[INFO]${NC} $*"; }
warn()  { echo -e "${YELLOW}[WARN]${NC} $*"; }
error() { echo -e "${RED}[ERROR]${NC} $*"; exit 1; }

# ── 参数 ──
OUTPUT_DIR="$PROJECT_ROOT/release"
SKIP_PORTAL=false
LIST_ONLY=false
while [[ $# -gt 0 ]]; do
    case "$1" in
        --output) OUTPUT_DIR="$2"; shift 2 ;;
        --skip-portal) SKIP_PORTAL=true; shift ;;
        --list-only) LIST_ONLY=true; shift ;;
        *) error "未知参数: $1" ;;
    esac
done

# ── Host 项目清单 ──
HOSTS=(
    "gateway/APIGateway/APIGateway.csproj:gateway:net8.0"
    "services/Identity.Host/Identity.Host.csproj:identity:net8.0"
    "services/Teams.Host/Teams.Host.csproj:teams:net8.0"
    "services/Applications.Host/Applications.Host.csproj:applications:net8.0"
    "services/KnowledgeBase.Host/KnowledgeBase.Host.csproj:knowledgebase:net8.0"
    "services/Agents.Host/Agents.Host.csproj:agents:net8.0"
    "services/Conversation.Host/Conversation.Host.csproj:conversation:net8.0"
    "services/Portal.Host/Portal.Host.csproj:portal:net10.0"
)

if [ "$LIST_ONLY" = true ]; then
    info "可用的 Host 项目:"
    for entry in "${HOSTS[@]}"; do
        IFS=':' read -r proj name tfm <<< "$entry"
        echo "  $name  ($tfm)  $proj"
    done
    exit 0
fi

info "输出目录: $OUTPUT_DIR"
mkdir -p "$OUTPUT_DIR"

# ── 构建 ──
TOTAL=${#HOSTS[@]}
COUNT=0
FAILED=0

for entry in "${HOSTS[@]}"; do
    IFS=':' read -r proj name tfm <<< "$entry"

    if [ "$SKIP_PORTAL" = true ] && [ "$name" = "portal" ]; then
        warn "  跳过 $name ($tfm)"
        continue
    fi

    COUNT=$((COUNT + 1))
    target="$OUTPUT_DIR/$name"

    info "[$COUNT/$TOTAL] 发布 $name ($tfm)..."
    if ! dotnet publish "$BACKEND_DIR/$proj" \
        --configuration Release \
        --framework "$tfm" \
        --output "$target" \
        --self-contained false \
        -p:EnvironmentName=Production \
        -p:DebugType=none \
        -p:GenerateDocumentationFile=false 2>&1 | sed 's/^/    /'; then
        warn "  ✗ $name 发布失败"
        FAILED=$((FAILED + 1))
        continue
    fi

    # 清理不必要的文件
    rm -f "$target"/*.pdb "$target"/*.xml 2>/dev/null || true

    echo "    ✓ 输出: $target ($(du -sh "$target" | cut -f1))"
done

# ── 汇总 ──
echo ""
if [ "$FAILED" -eq 0 ]; then
    info "全部发布成功! ($COUNT 个服务)"
    info "产物目录: $OUTPUT_DIR"
    echo ""
    du -sh "$OUTPUT_DIR"/*/ | sort -t. -k2
else
    warn "完成: $((COUNT - FAILED)) 成功, $FAILED 失败"
fi
