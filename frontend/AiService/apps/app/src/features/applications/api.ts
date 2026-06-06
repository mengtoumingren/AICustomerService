import { ApiError, authenticatedRequestJson } from "../../lib/http";

export type ApplicationStatus = 0 | 1;

export type ApplicationSummaryDto = {
  id: string;
  appId: string;
  name: string;
  description: string;
  status: ApplicationStatus;
};

export type ApplicationDto = ApplicationSummaryDto & {
  ownerAccountId: string;
  ownerAccount: string;
  createdAt: string;
  isAdmin: boolean;
};

export type CreateApplicationPayload = {
  name: string;
  description?: string;
};

export type UpdateApplicationPayload = {
  name: string;
  description?: string;
};

export type ClientLoginConfigDto = {
  applicationId: string;
  clientCode: string;
  clientName: string;
  clientSecret: string;
  authUrl: string;
  clientPageBaseUrl: string;
  allowedFramingDomains: string[];
  updatedAt: string;
};

export type ApplicationConfigDto = {
  applicationId: string;
  appId: string;
  sessionWindowHours: number;
  maxMemberCount: number;
  updatedAt: string;
};

export type ApplicationMemberStatus = 0 | 1;

export type ServiceStatus = 0 | 1;

export type MemberTagDto = {
  id: string;
  dimension: string;
  tagValue: string;
};

export type ApplicationMemberDto = {
  id: string;
  memberAccountId: string;
  memberAccount: string;
  memberEmail: string;
  isOwner: boolean;
  isAdmin: boolean;
  status: ApplicationMemberStatus;
  ticketServiceStatus: ServiceStatus;
  customerServiceStatus: ServiceStatus;
  tags: MemberTagDto[];
  updatedAt: string;
};

export type PagedResultDto<T> = {
  totalCount: number;
  items: T[];
};

export type BatchOperationResultDto<T> = {
  successItems: T[];
  failedKeys: string[];
};

export type UpsertClientLoginConfigPayload = {
  clientCode: string;
  clientName: string;
  clientSecret: string;
  authUrl: string;
  clientPageBaseUrl?: string;
};

export type UpsertApplicationConfigPayload = {
  sessionWindowHours: number;
};

export type AddApplicationMembersPayload = {
  memberEmails: string[];
};

export type RemoveApplicationMembersPayload = {
  memberIds: string[];
};

export async function getCreatedApplications() {
  return authenticatedRequestJson<ApplicationSummaryDto[]>(
    "/applications-service/api/Applications/created",
  );
}

export async function getJoinedApplications() {
  return authenticatedRequestJson<ApplicationSummaryDto[]>(
    "/applications-service/api/Applications/joined",
  );
}

export async function getApplication(applicationId: string) {
  return authenticatedRequestJson<ApplicationDto>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}`,
  );
}

export async function createApplication(payload: CreateApplicationPayload) {
  return authenticatedRequestJson<ApplicationDto>("/applications-service/api/Applications", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function updateApplication(applicationId: string, payload: UpdateApplicationPayload) {
  return authenticatedRequestJson<ApplicationDto>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export async function changeApplicationStatus(applicationId: string, enable: boolean) {
  return authenticatedRequestJson<void>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/status?enable=${String(enable)}`,
    {
      method: "POST",
    },
  );
}

export async function getApplicationConfig(applicationId: string) {
  try {
    return await authenticatedRequestJson<ApplicationConfigDto>(
      `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/config`,
    );
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) {
      return null;
    }

    throw error;
  }
}

export async function upsertApplicationConfig(
  applicationId: string,
  payload: UpsertApplicationConfigPayload,
) {
  return authenticatedRequestJson<ApplicationConfigDto>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/config`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export async function getClientLoginConfig(applicationId: string) {
  try {
    return await authenticatedRequestJson<ClientLoginConfigDto>(
      `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/client-login-config`,
    );
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) {
      return null;
    }

    throw error;
  }
}

export async function upsertClientLoginConfig(
  applicationId: string,
  payload: UpsertClientLoginConfigPayload,
) {
  return authenticatedRequestJson<ClientLoginConfigDto>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/client-login-config`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export function formatApplicationStatus(status: ApplicationStatus) {
  return status === 1 ? "运行中" : "已停用";
}

export function applicationStatusTone(status: ApplicationStatus): "success" | "danger" {
  return status === 1 ? "success" : "danger";
}

export async function getApplicationMembers(applicationId: string, page = 1, pageSize = 20) {
  return authenticatedRequestJson<PagedResultDto<ApplicationMemberDto>>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members?page=${page}&pageSize=${pageSize}`,
  );
}

export async function addApplicationMembers(
  applicationId: string,
  payload: AddApplicationMembersPayload,
) {
  return authenticatedRequestJson<BatchOperationResultDto<ApplicationMemberDto>>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function removeApplicationMembers(
  applicationId: string,
  payload: RemoveApplicationMembersPayload,
) {
  return authenticatedRequestJson<BatchOperationResultDto<string>>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members`,
    {
      method: "DELETE",
      body: JSON.stringify(payload),
    },
  );
}

export async function changeApplicationMemberStatus(
  applicationId: string,
  memberId: string,
  enable: boolean,
) {
  return authenticatedRequestJson<void>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members/${encodeURIComponent(memberId)}/status`,
    {
      method: "POST",
      body: JSON.stringify({ enable }),
    },
  );
}

export function formatApplicationMemberStatus(status: ApplicationMemberStatus) {
  return status === 1 ? "已启用" : "已停用";
}

export function formatTicketServiceStatus(status: ServiceStatus) {
  return status === 1 ? "开启工单服务" : "关闭工单服务";
}

export function ticketServiceStatusTone(status: ServiceStatus): "success" | "warning" {
  return status === 1 ? "success" : "warning";
}

export function formatCustomerServiceStatus(status: ServiceStatus) {
  return status === 1 ? "开启客服服务" : "关闭客服服务";
}

export function customerServiceStatusTone(status: ServiceStatus): "success" | "warning" {
  return status === 1 ? "success" : "warning";
}

export async function updateTicketServiceStatus(
  applicationId: string,
  memberId: string,
  enable: boolean,
) {
  return authenticatedRequestJson<void>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members/${encodeURIComponent(memberId)}/ticket-service-status`,
    {
      method: "POST",
      body: JSON.stringify({ enable }),
    },
  );
}

export async function updateCustomerServiceStatus(
  applicationId: string,
  memberId: string,
  enable: boolean,
) {
  return authenticatedRequestJson<void>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members/${encodeURIComponent(memberId)}/customer-service-status`,
    {
      method: "POST",
      body: JSON.stringify({ enable }),
    },
  );
}

export async function changeMemberAdminStatus(
  applicationId: string,
  memberId: string,
  isAdmin: boolean,
) {
  return authenticatedRequestJson<void>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members/${encodeURIComponent(memberId)}/admin-status`,
    {
      method: "POST",
      body: JSON.stringify({ isAdmin }),
    },
  );
}

export async function getMemberTags(applicationId: string, memberId: string, page = 1, pageSize = 20) {
  return authenticatedRequestJson<PagedResultDto<MemberTagDto>>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members/${encodeURIComponent(memberId)}/tags?page=${page}&pageSize=${pageSize}`,
  );
}

export async function addOrUpdateMemberTag(
  applicationId: string,
  memberId: string,
  payload: { dimension: string; tagValue: string },
) {
  return authenticatedRequestJson<MemberTagDto>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members/${encodeURIComponent(memberId)}/tags`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function removeMemberTag(
  applicationId: string,
  memberId: string,
  tagId: string,
) {
  return authenticatedRequestJson<void>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/members/${encodeURIComponent(memberId)}/tags/${encodeURIComponent(tagId)}`,
    {
      method: "DELETE",
    },
  );
}

export function applicationMemberStatusTone(
  status: ApplicationMemberStatus,
): "success" | "warning" {
  return status === 1 ? "success" : "warning";
}

// PII Detection Types

export type PiiDetectionMethod = 0 | 1 | 2; // Regex=0, Keyword=1, LLM=2
export type PiiProcessingMethod = 0 | 1; // Detect=0, Desensitize=1

export type PiiDetectionRuleDto = {
  id: string;
  applicationId: string;
  name: string;
  sensitiveType: string;
  detectionMethod: PiiDetectionMethod;
  detectionContent: string;
  processingMethod: PiiProcessingMethod;
  replacementText?: string | null;
  isEnabled: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type CreatePiiDetectionRulePayload = {
  name: string;
  sensitiveType: string;
  detectionMethod: PiiDetectionMethod;
  detectionContent: string;
  processingMethod: PiiProcessingMethod;
  replacementText?: string | null;
};

export type UpdatePiiDetectionRulePayload = CreatePiiDetectionRulePayload;

export const PII_DETECTION_METHOD_LABELS: Record<PiiDetectionMethod, string> = {
  0: "正则表达式",
  1: "关键词",
  2: "LLM 检测",
};

export const PII_PROCESSING_METHOD_LABELS: Record<PiiProcessingMethod, string> = {
  0: "检测拦截",
  1: "脱敏处理",
};

export const PII_SENSITIVE_TYPE_PRESETS = [
  { value: "phone", label: "手机号" },
  { value: "id_card", label: "身份证号" },
  { value: "bank_card", label: "银行卡号" },
  { value: "email", label: "邮箱地址" },
  { value: "address", label: "地址" },
  { value: "ip", label: "IP 地址" },
];

export async function getPiiDetectionRules(applicationId: string, page = 1, pageSize = 20) {
  return authenticatedRequestJson<PagedResultDto<PiiDetectionRuleDto>>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/pii-rules?page=${page}&pageSize=${pageSize}`,
  );
}

export async function createPiiDetectionRule(
  applicationId: string,
  payload: CreatePiiDetectionRulePayload,
) {
  return authenticatedRequestJson<PiiDetectionRuleDto>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/pii-rules`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function updatePiiDetectionRule(
  applicationId: string,
  ruleId: string,
  payload: UpdatePiiDetectionRulePayload,
) {
  return authenticatedRequestJson<PiiDetectionRuleDto>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/pii-rules/${encodeURIComponent(ruleId)}`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export async function deletePiiDetectionRule(applicationId: string, ruleId: string) {
  return authenticatedRequestJson<void>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/pii-rules/${encodeURIComponent(ruleId)}`,
    {
      method: "DELETE",
    },
  );
}

// Framing domains

export type AllowedFramingDomainsPayload = {
  domains: string[];
};

export async function getAllowedFramingDomains(applicationId: string) {
  return authenticatedRequestJson<string[]>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/framing-domains`,
  );
}

export async function updateAllowedFramingDomains(
  applicationId: string,
  payload: AllowedFramingDomainsPayload,
) {
  return authenticatedRequestJson<ClientLoginConfigDto>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/framing-domains`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export async function changePiiRuleStatus(
  applicationId: string,
  ruleId: string,
  enable: boolean,
) {
  return authenticatedRequestJson<void>(
    `/applications-service/api/Applications/${encodeURIComponent(applicationId)}/pii-rules/${encodeURIComponent(ruleId)}/status?enable=${String(enable)}`,
    {
      method: "PATCH",
    },
  );
}