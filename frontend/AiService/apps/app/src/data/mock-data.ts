export const overviewMetrics = [
  { label: "团队成员", value: "12", hint: "3 位待处理申请" },
  { label: "在线会话", value: "18", hint: "平均首响 36s" },
  { label: "知识条目", value: "1,284", hint: "最近 24h 新增 32 条" },
  { label: "启用技能", value: "9", hint: "其中 2 个仅客服端可见" },
] as const;

export const teamMembers = [
  { name: "Lynn Chen", role: "Owner", email: "lynn@acme.io", status: "已启用" },
  { name: "Mina Gao", role: "Support", email: "mina@acme.io", status: "邀请中" },
  { name: "Rex Wu", role: "Analyst", email: "rex@acme.io", status: "已启用" },
] as const;

export const queueItems = [
  { title: "退款状态咨询", meta: "买家 #CN1029 · 1 分钟前", amount: "+¥500.00", tone: "success" as const },
  { title: "插件授权失败", meta: "企业客户 · 待人工接入", amount: "-¥12.50", tone: "warning" as const },
  { title: "团队席位调整", meta: "机构管理员 · 已分配 Mina", amount: "+1 席位", tone: "info" as const },
] as const;

export const teamInvitationsSent = [
  { team: "Acme 服务团队", target: "Mina Gao", email: "mina@acme.io", status: "等待接受" },
  { team: "Billing Desk", target: "Rex Wu", email: "rex@acme.io", status: "等待审批" },
] as const;

export const teamInvitationsReceived = [
  { team: "Northwind Support", owner: "northwind_admin", status: "邀请中" },
  { team: "Fabrikam Sales", owner: "fabrikam_owner", status: "待处理" },
] as const;

export const organizationFields = [
  { label: "机构名称", value: "Acme China Ltd." },
  { label: "国家/地区", value: "中国 / 上海" },
  { label: "邮编", value: "200120" },
  { label: "默认联系人", value: "mengt@example.com" },
] as const;

export const securityItems = [
  { label: "登录方式", value: "邮箱密码 + GitHub OAuth" },
  { label: "最近登录", value: "今天 09:42 · Chrome / Windows" },
  { label: "双重验证", value: "未启用" },
  { label: "活跃会话", value: "3 个设备" },
] as const;

export const applicationMetrics = [
  { label: "会话窗口期", value: "24h", hint: "用于 AI 上下文裁剪" },
  { label: "应用成员", value: "8", hint: "2 人仅查看权限" },
  { label: "知识分类", value: "14", hint: "最近导入 3 个批次" },
  { label: "今日对话", value: "62", hint: "人工接管 11 次" },
] as const;

export const applicationMembers = [
  { name: "Lynn Chen", role: "Application Owner", status: "已启用" },
  { name: "Mina Gao", role: "Support", status: "已启用" },
  { name: "Rex Wu", role: "Knowledge Admin", status: "停用中" },
] as const;

export const knowledgeEntries = [
  { title: "退款政策", detail: "财务 / 18 篇条目", tone: "success" as const },
  { title: "插件安装", detail: "产品 / 42 篇条目", tone: "info" as const },
  { title: "权限与席位", detail: "团队 / 16 篇条目", tone: "warning" as const },
] as const;
