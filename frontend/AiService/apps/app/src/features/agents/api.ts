import { authenticatedRequestJson, buildUrl, ApiError } from "../../lib/http";
import { ensureSessionTokens } from "../../auth/session";

export type AgentSkillStatus = 0 | 1;
export type AgentSkillScope = 0 | 1 | 2 | 3;

export type PagedResultDto<T> = {
  totalCount: number;
  items: T[];
};

export type AgentToolDescriptorDto = {
  name: string;
  description: string;
  inputDescription: string;
  scope: string;
  parameters?: {
    name: string;
    typeName: string;
    isRequired?: boolean;
    description: string;
  }[];
};

export type AgentToolVariableDto = {
  id: string;
  appId: string;
  name: string;
  value: string;
  description: string;
  isConfidential: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type CreateAgentToolVariablePayload = {
  name: string;
  value: string;
  description?: string;
  isConfidential: boolean;
};

export type UpdateAgentToolVariablePayload = CreateAgentToolVariablePayload;

export type AgentSkillSummaryDto = {
  id: string;
  appId: string;
  name: string;
  description: string;
  status: AgentSkillStatus;
  availableScopes: AgentSkillScope;
  updatedAtUtc: string;
};

export type AgentSkillDto = AgentSkillSummaryDto & {
  content: string;
  createdAtUtc: string;
};

export type CreateAgentSkillPayload = {
  name: string;
  description?: string;
  content: string;
  availableScopes: AgentSkillScope;
};

export type UpdateAgentSkillPayload = CreateAgentSkillPayload;

export type InvokeAgentMessageDto = {
  role: "user" | "assistant" | "system";
  content: string;
};

export type InvokeAgentPayload = {
  appId: string;
  scope: AgentSkillScope;
  input: string;
  account?: string;
  externalPlatform?: string;
  externalUserId?: string;
  maxIterations?: number;
  temperature?: number;
  history?: InvokeAgentMessageDto[];
};

export type AgentInvocationResponseDto = {
  appId: string;
  scope: AgentSkillScope;
  content: string;
  provider: string;
  model: string;
  maxIterations: number;
  appliedSkillNames: string[];
  timestampUtc: string;
};

export type GeneratePluginResponse = {
  name: string;
  description: string;
  prompt: string;
  sourceCode: string;
  messageTypes: string[];
};

export type GenerateSkillResponse = {
  name: string;
  description: string;
  content: string;
  availableScopes: number;
};

export async function getAgentTools(appId?: string) {
  const params = appId ? `?appId=${encodeURIComponent(appId)}` : "";
  return authenticatedRequestJson<AgentToolDescriptorDto[]>(
    `/agents-service/api/Agents/tools${params}`,
  );
}

// ---- Custom Tool Management ----

export type CustomToolDto = {
  id: string;
  appId: string;
  name: string;
  description: string;
  packageFileName: string;
  entryDllName: string;
  version: string;
  isEnabled: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type PagedCustomTools = {
  totalCount: number;
  items: CustomToolDto[];
};

export async function getCustomTools(appId: string, page = 1, pageSize = 20) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (appId) params.set("appId", appId);
  return authenticatedRequestJson<PagedCustomTools>(
    `/agents-service/api/Agents/custom-tools?${params.toString()}`,
  );
}

export async function createCustomTool(appId: string, name: string, description: string, entryDllName: string, version: string, file: File) {
  const formData = new FormData();
  formData.append("appId", appId);
  formData.append("name", name);
  formData.append("description", description);
  formData.append("entryDllName", entryDllName);
  formData.append("version", version);
  formData.append("packageFile", file);

  const tokens = await ensureSessionTokens();
  if (!tokens?.accessToken) {
    throw new ApiError("需要身份验证", 401, null);
  }

  const response = await fetch(buildUrl(`/agents-service/api/Agents/custom-tools`), {
    method: "POST",
    headers: { Authorization: `Bearer ${tokens.accessToken}` },
    body: formData,
  });

  if (!response.ok) {
    throw new ApiError(`创建自定义工具失败`, response.status, await response.text().catch(() => null));
  }

  return response.json() as Promise<CustomToolDto>;
}

export async function updateCustomToolInfo(toolId: string, payload: { name: string; description: string }) {
  return authenticatedRequestJson<CustomToolDto>(
    `/agents-service/api/Agents/custom-tools/${encodeURIComponent(toolId)}`,
    { method: "PUT", body: JSON.stringify(payload) },
  );
}

export async function updateCustomToolPackage(toolId: string, entryDllName: string, version: string, file: File) {
  const formData = new FormData();
  formData.append("entryDllName", entryDllName);
  formData.append("version", version);
  formData.append("packageFile", file);

  const tokens = await ensureSessionTokens();
  if (!tokens?.accessToken) {
    throw new ApiError("需要身份验证", 401, null);
  }

  const response = await fetch(buildUrl(`/agents-service/api/Agents/custom-tools/${encodeURIComponent(toolId)}/package`), {
    method: "PUT",
    headers: { Authorization: `Bearer ${tokens.accessToken}` },
    body: formData,
  });

  if (!response.ok) {
    throw new ApiError("更新自定义工具包失败", response.status, await response.text().catch(() => null));
  }

  return response.json() as Promise<CustomToolDto>;
}

export async function deleteCustomTool(toolId: string) {
  return authenticatedRequestJson<void>(
    `/agents-service/api/Agents/custom-tools/${encodeURIComponent(toolId)}`,
    { method: "DELETE" },
  );
}

export async function changeCustomToolStatus(toolId: string, enable: boolean) {
  return authenticatedRequestJson<void>(
    `/agents-service/api/Agents/custom-tools/${encodeURIComponent(toolId)}/status`,
    { method: "POST", body: JSON.stringify({ enable }) },
  );
}

export async function getAgentToolVariables(appId: string) {
  return authenticatedRequestJson<AgentToolVariableDto[]>(
    `/agents-service/api/Agents/${encodeURIComponent(appId)}/tool-variables`,
  );
}

export async function createAgentToolVariable(appId: string, payload: CreateAgentToolVariablePayload) {
  return authenticatedRequestJson<AgentToolVariableDto>(`/agents-service/api/Agents/${encodeURIComponent(appId)}/tool-variables`, {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function updateAgentToolVariable(variableId: string, payload: UpdateAgentToolVariablePayload) {
  return authenticatedRequestJson<AgentToolVariableDto>(`/agents-service/api/Agents/tool-variables/${encodeURIComponent(variableId)}`, {
    method: "PUT",
    body: JSON.stringify(payload),
  });
}

export async function deleteAgentToolVariable(variableId: string) {
  return authenticatedRequestJson<void>(`/agents-service/api/Agents/tool-variables/${encodeURIComponent(variableId)}`, {
    method: "DELETE",
  });
}

export async function getSystemSkills() {
  return authenticatedRequestJson<AgentSkillDto[]>("/agents-service/api/Agents/skills/built-in");
}

export async function getAgentSkills(appId: string, scope?: Exclude<AgentSkillScope, 0>, page = 1, pageSize = 100) {
  const params = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  });

  if (scope) {
    params.set("scope", String(scope));
  }

  return authenticatedRequestJson<PagedResultDto<AgentSkillSummaryDto>>(
    `/agents-service/api/Agents/${encodeURIComponent(appId)}/skills?${params.toString()}`,
  );
}

export async function getAgentSkill(skillId: string) {
  return authenticatedRequestJson<AgentSkillDto>(`/agents-service/api/Agents/skills/${encodeURIComponent(skillId)}`);
}

export async function createAgentSkill(appId: string, payload: CreateAgentSkillPayload) {
  return authenticatedRequestJson<AgentSkillDto>(`/agents-service/api/Agents/${encodeURIComponent(appId)}/skills`, {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function updateAgentSkill(skillId: string, payload: UpdateAgentSkillPayload) {
  return authenticatedRequestJson<AgentSkillDto>(`/agents-service/api/Agents/skills/${encodeURIComponent(skillId)}`, {
    method: "PUT",
    body: JSON.stringify(payload),
  });
}

export async function deleteAgentSkill(skillId: string) {
  return authenticatedRequestJson<void>(`/agents-service/api/Agents/skills/${encodeURIComponent(skillId)}`, {
    method: "DELETE",
  });
}

export async function changeAgentSkillStatus(skillId: string, enable: boolean) {
  return authenticatedRequestJson<void>(`/agents-service/api/Agents/skills/${encodeURIComponent(skillId)}/status`, {
    method: "POST",
    body: JSON.stringify({ enable }),
  });
}

export async function invokeAgent(appId: string, payload: Omit<InvokeAgentPayload, "appId">) {
  return authenticatedRequestJson<AgentInvocationResponseDto>(`/agents-service/api/Agents/${encodeURIComponent(appId)}/invoke`, {
    method: "POST",
    body: JSON.stringify({
      ...payload,
      appId,
      history: payload.history ?? [],
    }),
  });
}

export async function generatePlugin(appId: string, description: string) {
  return authenticatedRequestJson<GeneratePluginResponse>(
    `/agents-service/api/Agents/${encodeURIComponent(appId)}/generate-plugin`,
    {
      method: "POST",
      body: JSON.stringify({ description }),
    }
  );
}

export async function generateSkill(appId: string, description: string) {
  return authenticatedRequestJson<GenerateSkillResponse>(
    `/agents-service/api/Agents/${encodeURIComponent(appId)}/generate-skill`,
    {
      method: "POST",
      body: JSON.stringify({ description }),
    }
  );
}

export function formatAgentSkillStatus(status: AgentSkillStatus) {
  return status === 1 ? "已启用" : "已停用";
}

export function agentSkillStatusTone(status: AgentSkillStatus): "success" | "warning" {
  return status === 1 ? "success" : "warning";
}

export function formatAgentToolScope(scope: string) {
  if (scope === "All") {
    return "客服 + 客户";
  }
  if (scope === "Customer") {
    return "客户";
  }
  if (scope === "Agent") {
    return "客服";
  }
  return "未配置";
}

export function formatAgentSkillScope(scope: AgentSkillScope) {
  if (scope === 3) {
    return "客服 + 客户";
  }

  if (scope === 1) {
    return "客服";
  }

  if (scope === 2) {
    return "客户";
  }

  return "未配置";
}

export function agentSkillScopeOptions() {
  return [
    { value: 1 as const, label: "客服" },
    { value: 2 as const, label: "客户" },
  ];
}

// ---- Model Provider Management ----

export type ModelProviderDto = {
  id: string;
  appId: string;
  providerName: string;
  providerCode: string;
  providerType: string;
  configContent: string;
  isEnabled: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type PagedModelProviders = {
  totalCount: number;
  items: ModelProviderDto[];
};

export type CreateModelProviderPayload = {
  appId: string;
  providerName: string;
  providerCode: string;
  providerType: string;
  configContent: string;
};

export type UpdateModelProviderPayload = {
  providerName: string;
  providerCode: string;
  providerType: string;
  configContent: string;
};

export async function getModelProviders(appId: string, page = 1, pageSize = 20) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (appId) params.set("appId", appId);
  return authenticatedRequestJson<PagedModelProviders>(
    `/agents-service/api/Agents/model-providers?${params.toString()}`,
  );
}

export async function getModelProvider(id: string) {
  return authenticatedRequestJson<ModelProviderDto>(
    `/agents-service/api/Agents/model-providers/${encodeURIComponent(id)}`,
  );
}

export async function createModelProvider(payload: CreateModelProviderPayload) {
  return authenticatedRequestJson<ModelProviderDto>("/agents-service/api/Agents/model-providers", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export async function updateModelProvider(id: string, payload: UpdateModelProviderPayload) {
  return authenticatedRequestJson<ModelProviderDto>(
    `/agents-service/api/Agents/model-providers/${encodeURIComponent(id)}`,
    { method: "PUT", body: JSON.stringify(payload) },
  );
}

export async function deleteModelProvider(id: string) {
  return authenticatedRequestJson<void>(
    `/agents-service/api/Agents/model-providers/${encodeURIComponent(id)}`,
    { method: "DELETE" },
  );
}

export async function changeModelProviderStatus(id: string, enable: boolean) {
  return authenticatedRequestJson<void>(
    `/agents-service/api/Agents/model-providers/${encodeURIComponent(id)}/status`,
    { method: "POST", body: JSON.stringify({ enable }) },
  );
}

// ---- Default Model Call Usage ----

export type AgentCallUsageDto = {
  monthlyCallCount: number;
  limitCount: number;
  totalCallCount: number;
  nextResetDate: string;
  hasUsageRecord: boolean;
};

export async function getDefaultModelCallUsage(appId: string) {
  return authenticatedRequestJson<AgentCallUsageDto>(
    `/agents-service/api/Agents/model-providers/call-usage?appId=${encodeURIComponent(appId)}`,
  );
}