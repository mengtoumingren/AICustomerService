#!/usr/bin/env bash
set -euo pipefail

# =============================================================================
# AiService — 系统初始化脚本
# 适用: Debian 12 / Ubuntu 22.04+
# 运行: sudo bash setup.sh
# =============================================================================

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

# ── 配色 ──
RED='\033[0;31m'; GREEN='\033[0;32m'; YELLOW='\033[1;33m'; NC='\033[0m'
info()  { echo -e "${GREEN}[INFO]${NC} $*"; }
warn()  { echo -e "${YELLOW}[WARN]${NC} $*"; }
error() { echo -e "${RED}[ERROR]${NC} $*"; exit 1; }

# ── 检查 root ──
[[ $EUID -eq 0 ]] || error "请使用 sudo 运行此脚本"

# ── 1. 系统依赖 ──
info ">>> 更新系统包索引..."
apt-get update -qq

info ">>> 安装系统依赖..."
apt-get install -y -qq --no-install-recommends \
    curl wget gnupg2 ca-certificates \
    nginx \
    postgresql postgresql-client \
    redis-server \
    rabbitmq-server \
    apt-transport-https \
    software-properties-common \
    lsb-release unzip

# ── 2. .NET SDK / Runtime ──
if ! command -v dotnet &>/dev/null; then
    info ">>> 安装 .NET SDK 8.0..."
    wget -q https://dot.net/v1/dotnet-install.sh -O /tmp/dotnet-install.sh
    chmod +x /tmp/dotnet-install.sh
    /tmp/dotnet-install.sh --channel 8.0 --install-dir /usr/share/dotnet
    ln -sf /usr/share/dotnet/dotnet /usr/local/bin/dotnet
    dotnet --list-sdks | head -1 && info ".NET SDK 安装完成" || warn ".NET SDK 安装可能有问题"
else
    info ">>> .NET SDK 已安装，跳过"
fi

# ── 3. Node.js / pnpm (用于构建前端) ──
if ! command -v node &>/dev/null; then
    info ">>> 安装 Node.js LTS..."
    curl -fsSL https://deb.nodesource.com/setup_lts.x | bash -
    apt-get install -y -qq nodejs
fi

if ! command -v pnpm &>/dev/null; then
    info ">>> 安装 pnpm..."
    npm install -g pnpm@latest
fi

# ── 4a. Qdrant (向量数据库) ──
if ! command -v qdrant &>/dev/null && [ ! -f /usr/local/bin/qdrant ]; then
    info ">>> 安装 Qdrant..."
    curl -fsSL https://github.com/qdrant/qdrant/releases/latest/download/qdrant-x86_64-unknown-linux-gnu.tar.gz \
        -o /tmp/qdrant.tar.gz
    tar -xzf /tmp/qdrant.tar.gz -C /tmp
    mv /tmp/qdrant /usr/local/bin/qdrant
    mkdir -p /var/lib/qdrant /etc/qdrant
    cp "$SCRIPT_DIR/infrastructure/qdrant/config.yaml" /etc/qdrant/config.yaml

    cat > /etc/systemd/system/qdrant.service << 'QDRANT'
[Unit]
Description=Qdrant Vector Database
After=network.target

[Service]
Type=simple
User=aiservice
Group=aiservice
ExecStart=/usr/local/bin/qdrant --config-path /etc/qdrant/config.yaml
Restart=on-failure
RestartSec=5

[Install]
WantedBy=multi-user.target
QDRANT

    systemctl enable qdrant
    systemctl start qdrant
fi

# ── 4b. Ollama (本地 Embedding 生成) ──
if ! command -v ollama &>/dev/null; then
    info ">>> 安装 Ollama..."
    curl -fsSL https://ollama.com/install.sh | sh

    # 仅监听本地
    mkdir -p /etc/systemd/system/ollama.service.d
    cat > /etc/systemd/system/ollama.service.d/override.conf << 'OLLAMA'
[Service]
Environment="OLLAMA_HOST=127.0.0.1:11434"
OLLAMA
    systemctl daemon-reload
    systemctl restart ollama

    # 后台拉取 Embedding 模型
    info ">>> 后台拉取 nomic-embed-text 模型..."
    su -c "ollama pull nomic-embed-text &>/dev/null &" ollama 2>/dev/null || ollama pull nomic-embed-text &>/dev/null &
else
    info ">>> Ollama 已安装，跳过"
fi

# ── 4c. Consul (服务注册与发现) ──
if ! command -v consul &>/dev/null; then
    info ">>> 安装 Consul..."
    CONSUL_VER=$(curl -sL https://api.github.com/repos/hashicorp/consul/releases/latest | grep tag_name | cut -d'"' -f4 | sed 's/^v//')
    curl -fsSL "https://releases.hashicorp.com/consul/${CONSUL_VER}/consul_${CONSUL_VER}_linux_amd64.zip" \
        -o /tmp/consul.zip
    unzip -o /tmp/consul.zip -d /usr/local/bin/
    rm /tmp/consul.zip

    # 创建 consul 用户
    id -u consul &>/dev/null || useradd --system --no-create-home --shell /usr/sbin/nologin consul
    mkdir -p /var/lib/consul /etc/consul.d

    # 部署配置
    cp "$SCRIPT_DIR/infrastructure/consul/consul.hcl" /etc/consul.d/consul.hcl
    cp "$SCRIPT_DIR/infrastructure/consul/consul.service" /etc/systemd/system/consul.service
    chown -R consul:consul /var/lib/consul /etc/consul.d

    systemctl daemon-reload
    systemctl enable consul
    systemctl start consul
else
    info ">>> Consul 已安装，跳过"
fi

# ── 5. 创建 aiservice 用户 ──
if ! id -u aiservice &>/dev/null; then
    info ">>> 创建 aiservice 系统用户..."
    useradd --system --no-create-home --shell /usr/sbin/nologin aiservice
fi

# ── 6. 创建目录结构 ──
info ">>> 创建部署目录..."
mkdir -p /opt/aiservice/{gateway,identity,teams,applications,knowledgebase,agents,conversation,portal}
mkdir -p /var/www/aiservice/{marketing,app}
mkdir -p /var/log/aiservice
mkdir -p /etc/aiservice
chown -R aiservice:aiservice /opt/aiservice /var/log/aiservice
chown -R www-data:www-data /var/www/aiservice

# ── 7. PostgreSQL 初始化 ──
info ">>> 配置 PostgreSQL..."
systemctl enable postgresql
systemctl start postgresql

su - postgres -c "psql -tc \"SELECT 1 FROM pg_roles WHERE rolname='aiservice'\" | grep -q 1" || \
    su - postgres -c "psql -c \"CREATE USER aiservice WITH PASSWORD 'CHANGE_ME_DEPLOY';\""
for db in aiservice_identity aiservice_teams aiservice_applications aiservice_knowledgebase aiservice_conversation aiservice_agents; do
    su - postgres -c "psql -tc \"SELECT 1 FROM pg_database WHERE datname='$db'\" | grep -q 1" || \
        su - postgres -c "psql -c \"CREATE DATABASE $db OWNER aiservice;\""
done
su - postgres -c "psql -c \"ALTER USER aiservice WITH PASSWORD 'CHANGE_ME_DEPLOY';\""

# 复制 PostgreSQL 调优配置
info ">>> 部署 PostgreSQL 调优配置..."
PG_CONF_DIR=$(find /etc/postgresql -maxdepth 1 -type d -name '*main*' -o -name '*[0-9]*' | head -1)
if [ -n "$PG_CONF_DIR" ]; then
    cat "$SCRIPT_DIR/infrastructure/postgresql/postgresql-tuning.conf" >> "$PG_CONF_DIR/postgresql.conf"
    systemctl restart postgresql
fi

# ── 8. Redis ──
info ">>> 配置 Redis..."
systemctl enable redis-server
systemctl start redis-server
# 追加生产配置
cat "$SCRIPT_DIR/infrastructure/redis/redis-production.conf" >> /etc/redis/redis.conf 2>/dev/null || true
systemctl restart redis-server

# ── 9. RabbitMQ ──
info ">>> 配置 RabbitMQ..."
systemctl enable rabbitmq-server
systemctl start rabbitmq-server

# 部署生产配置
mkdir -p /etc/rabbitmq
cp "$SCRIPT_DIR/infrastructure/rabbitmq/rabbitmq-production.conf" /etc/rabbitmq/rabbitmq.conf

rabbitmqctl add_user aiservice CHANGE_ME_DEPLOY 2>/dev/null || true
rabbitmqctl set_permissions -p / aiservice ".*" ".*" ".*"
systemctl restart rabbitmq-server

# ── 10. 安装应用 systemd 服务 ──
info ">>> 安装 AiService systemd 单元文件..."
cp "$SCRIPT_DIR"/systemd/aiservice-*.service /etc/systemd/system/
systemctl daemon-reload

# ── 11. 安装 nginx 配置 ──
info ">>> 安装 nginx 配置 (请编辑 server_name 后启用)..."
cp "$SCRIPT_DIR"/nginx/aiservice.conf /etc/nginx/sites-available/aiservice.conf

# ── 12. 自签名 SSL 证书 (占位) ──
if [ ! -f /etc/ssl/certs/aiservice/fullchain.pem ]; then
    info ">>> 生成自签名 SSL 证书 (占位)..."
    mkdir -p /etc/ssl/certs/aiservice
    openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
        -keyout /etc/ssl/certs/aiservice/privkey.pem \
        -out /etc/ssl/certs/aiservice/fullchain.pem \
        -subj "/CN=aiservice.example.com/O=AiService" 2>/dev/null
fi

# ── 13. 基础设施 systemd 服务启用 ──
info ">>> 启动基础设施服务..."
for svc in postgresql redis-server rabbitmq-server consul qdrant ollama; do
    systemctl enable "$svc" 2>/dev/null || true
    systemctl start "$svc" 2>/dev/null || warn "  $svc 启动失败 (可忽略)"
done

# ── 完成 ──
info "${GREEN}========================================${NC}"
info "${GREEN}  系统初始化完成!${NC}"
info "${GREEN}========================================${NC}"
echo ""
echo "接下来:"
echo "  1. 编辑 /etc/nginx/sites-available/aiservice.conf 修改 server_name"
echo "  2. 配置 /etc/aiservice/env 填入生产环境变量"
echo "  3. 运行 deploy.sh 构建并部署应用"
echo ""
echo "基础设施服务状态:"
for svc in postgresql redis-server rabbitmq-server consul qdrant ollama; do
    systemctl is-active "$svc" &>/dev/null && echo "  [✓] $svc" || echo "  [ ] $svc"
done
