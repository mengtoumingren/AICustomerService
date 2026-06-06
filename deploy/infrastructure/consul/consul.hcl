# =============================================================================
# Consul Agent 配置
# 路径: /etc/consul.d/consul.hcl
# 安装: 创建 consul 用户后放置在 /etc/consul.d/
# =============================================================================

# ── 节点身份 ──
node_name = "aiservice-node-1"
datacenter = "dc1"

# ── 网络 ──
bind_addr   = "0.0.0.0"
client_addr = "0.0.0.0"    # 允许本机服务访问 8500
advertise_addr = "{{ GetPrivateIP }}"

# ── 端口 ──
ports {
  http = 8500   # HTTP API (仅内网)
  dns  = 8600
  serf_lan = 8301
  serf_wan = 8302
  server   = 8300
}

# ── 运行模式 ──
server    = true
bootstrap_expect = 1           # 单节点集群，多节点时改为 3 或 5

# ── 数据目录 ──
data_dir = "/var/lib/consul"

# ── 健康检查 ──
enable_health_check_http = true
enable_central_service_config = true

# ── 服务注册 ──
enable_service_registration = true

# ── 日志 ──
log_level = "INFO"
log_json  = true

# ── ACL (生产环境建议开启) ──
acl {
  enabled = false
  default_policy = "allow"
  # enabled = true
  # default_policy = "deny"
  # tokens {
  #   master = "${CONSUL_MASTER_TOKEN}"
  # }
}

# ── 性能 ──
performance {
  raft_multiplier = 1
}

# ── TLS (生产环境建议开启) ──
# tls {
#   defaults {
#     cert_file = "/etc/consul.d/ssl/consul-cert.pem"
#     key_file  = "/etc/consul.d/ssl/consul-key.pem"
#   }
# }
