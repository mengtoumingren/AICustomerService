import { authenticatedRequestJson } from "../../lib/http";

export type AuditLogEntryDto = {
  id: string;
  accountId: string | null;
  operatorName: string | null;
  operatorSource: string | null;
  targetUserId: string | null;
  resourceType: string | null;
  resourceId: string | null;
  serviceName: string;
  actionType: string;
  result: string;
  actionTime: string;
  description: string | null;
  remarks: string | null;
  detail: string | null;
  clientIp: string | null;
  userAgent: string | null;
  correlationId: string | null;
  tenantId: string | null;
  appId: string | null;
  durationMs: number | null;
  createdAt: string;
};

export type AuditLogQueryDto = {
  serviceName?: string | null;
  actionType?: string | null;
  resourceType?: string | null;
  accountId?: string | null;
  targetUserId?: string | null;
  result?: string | null;
  appId?: string | null;
  startTime?: string | null;
  endTime?: string | null;
  page: number;
  pageSize: number;
  selfScope?: boolean;
  ownedAppIds?: string[];
};

export type PagedResultDto<T> = {
  totalCount: number;
  items: T[];
};

export const AUDIT_ACTION_TYPES = [
  { value: "UserLogin", label: "用户登录" },
  { value: "UserLogout", label: "用户登出" },
  { value: "UserCreated", label: "创建用户" },
  { value: "TeamCreated", label: "创建团队" },
  { value: "MemberInvited", label: "邀请成员" },
  { value: "MemberRemoved", label: "移除成员" },
  { value: "ApplicationCreated", label: "创建应用" },
  { value: "ApplicationDeleted", label: "删除应用" },
  { value: "KnowledgeBaseCreated", label: "创建知识库" },
  { value: "KnowledgeBaseDeleted", label: "删除知识库" },
  { value: "AgentCreated", label: "创建智能体" },
  { value: "AgentDeleted", label: "删除智能体" },
  { value: "ConversationClosed", label: "关闭会话" },
] as const;

export const AUDIT_SERVICES = [
  { value: "identity-service", label: "身份服务" },
  { value: "teams-service", label: "团队服务" },
  { value: "applications-service", label: "应用服务" },
  { value: "knowledgebase-service", label: "知识库服务" },
  { value: "agents-service", label: "智能体服务" },
  { value: "conversation-service", label: "会话服务" },
] as const;

export async function queryAuditLogs(query: AuditLogQueryDto) {
  return authenticatedRequestJson<PagedResultDto<AuditLogEntryDto>>(
    `/auditlog-service/api/auditlogs/query`,
    { method: "POST", body: JSON.stringify(query) },
  );
}

export function formatActionTime(iso: string) {
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`;
}

export function getActionTypeLabel(value: string): string {
  return AUDIT_ACTION_TYPES.find((t) => t.value === value)?.label ?? value;
}

export function getServiceLabel(value: string): string {
  return AUDIT_SERVICES.find((s) => s.value === value)?.label ?? value;
}
