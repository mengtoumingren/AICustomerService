import { customerAuthenticatedRequestJson } from "../../lib/http-customer";
import { authenticatedRequestJson, buildUrl, ApiError } from "../../lib/http";
import { ensureSessionTokens, refreshSessionTokens, clearSessionTokens } from "../../auth/session";

const customerConversationApiBase = "/conversation-service/api/CustomerConversations";
const agentConversationApiBase = "/conversation-service/api/AgentConversations";

export type ConversationAccessState = 0 | 1 | 2;
export type ConversationSessionStatus = 0 | 1;
export type ConversationParticipantType = 0 | 1 | 2;
export type ServiceEndType = 0 | 1 | 2;
export type ServiceEndReasonType = 0 | 1 | 2 | 3;
export type AiAssistantRole = 0 | 1 | 2;

export type PagedResultDto<T> = {
  totalCount: number;
  items: T[];
};

export type ConversationSessionDto = {
  id: string;
  appId: string;
  customerId: string;
  createdAtUtc: string;
  lastConversationAtUtc: string;
  lastServedAtUtc?: string | null;
  accessState: ConversationAccessState;
  latestServiceRecordId?: string | null;
  status: ConversationSessionStatus;
  agentUserId: string;
  isCustomerOnline: boolean;
  lastOnlineAtUtc?: string | null;
  lastOfflineAtUtc?: string | null;
};

export type ConversationMessageDto = {
  id: number;
  appId: string;
  conversationSessionId: string;
  customerId: string;
  senderType: ConversationParticipantType;
  senderId: string;
  messageContent: string;
  sentAtUtc: string;
  isRead: boolean;
};

export type ConversationMessageContentDto = {
  messageType: string;
  content: unknown;
};

export type ConversationRealtimeEvent = {
  type?: string;
  sessionId?: string;
  endType?: string;
  timestampUtc?: string;
  eventId?: string;
  tip?: string;
  queueEntryId?: string;
  agentUserId?: string;
  serviceRecordId?: string;
  messageId?: number;
  appId?: string;
  customerId?: string;
};

export const ConversationMessageType = {
  SystemStatusCustomerOnline: "system-status-customer-online",
  SystemStatusCustomerOffline: "system-status-customer-offline",
} as const;

export type ConversationMessageQueryDirection = "backward" | "forward";

export type GetConversationMessagesOptions = {
  startMessageId?: number;
  direction?: ConversationMessageQueryDirection;
  pageSize?: number;
  useCustomerAuth?: boolean;
};

export type ConversationReadStateDto = {
  userType: ConversationParticipantType;
  userId: string;
  latestReadMessageId: number;
  updatedAtUtc: string;
};

export type ConversationSessionListItemDto = {
  sessionId: string;
  appId: string;
  customerId: string;
  customerDescription: string | null;
  createdAtUtc: string;
  lastConversationAtUtc: string;
  status: string;
  accessState: string;
  isCustomerOnline: boolean;
  agentUserId: string | null;
  messageCount: number;
};

export type HumanServiceDispatchStatus = 0 | 1 | 2;

export type HumanServiceQueueEntryDto = {
  id: string;
  appId: string;
  conversationSessionId: string;
  customerId: string;
  requestedAtUtc: string;
  dispatchStatus: HumanServiceDispatchStatus;
  assignedAgentUserId?: string | null;
  dispatchedAtUtc?: string | null;
};

export type ManualDispatchPayload = {
  appId: string;
  queueEntryId: string;
  agentUserId: string;
};

export type ConversationServiceRecordDto = {
  id: string;
  appId: string;
  conversationSessionId: string;
  customerId: string;
  agentUserId: string;
  startedAtUtc: string;
  endedAtUtc?: string | null;
  endType?: ServiceEndType | null;
  updatedAtUtc: string;
};

export type SendAgentMessagePayload = {
  conversationSessionId: string;
  messageContent: string;
  agentUserId?: string;
};

export type AnalyzeConversationMessagePayload = {
  appId?: string;
  conversationSessionId: string;
  messageContent: string;
  sourceRole?: AiAssistantRole;
  sourceRoleId?: string;
};

export type AiAssistantMessageDto = {
  id: number;
  appId: string;
  conversationSessionId: string;
  role: AiAssistantRole;
  roleId: string;
  messageContent: string;
  createdAtUtc: string;
};

export type AiAnalysisResultDto = {
  appId: string;
  conversationSessionId: string;
  inputMessage: AiAssistantMessageDto;
  outputMessage: AiAssistantMessageDto;
  provider: string;
  model: string;
  timestampUtc: string;
};

export type StreamChunkDto = {
  type: string;
  content: string;
  isCompleted: boolean;
  timestampUtc: string;
};

export type UpdateReadStatePayload = {
  conversationSessionId: string;
  latestReadMessageId: number;
  userType?: ConversationParticipantType;
  userId?: string;
};

export type SendCustomerMessagePayload = {
  appId?: string;
  customerId?: string;
  messageContent: string;
};

export type RequestHumanServicePayload = {
  appId?: string;
  conversationSessionId?: string;
  customerId?: string;
};

export async function getHumanServiceQueue(appId: string, status?: HumanServiceDispatchStatus, page = 1, pageSize = 20) {
  const params = new URLSearchParams({
    appId,
    page: String(page),
    pageSize: String(pageSize),
  });

  if (status !== undefined) {
    params.set("status", String(status));
  }

  return authenticatedRequestJson<PagedResultDto<HumanServiceQueueEntryDto>>(
    `${agentConversationApiBase}/queue?${params.toString()}`,
  );
}

export async function claimHumanService(queueEntryId: string, appId?: string) {
  return authenticatedRequestJson<ConversationSessionDto>(
    `${agentConversationApiBase}/queue/claim`,
    {
      method: "POST",
      body: JSON.stringify({
        queueEntryId,
        appId,
      }),
    },
  );
}

export async function manualDispatch(payload: ManualDispatchPayload) {
  return authenticatedRequestJson<HumanServiceQueueEntryDto>(
    `${agentConversationApiBase}/queue/manual-dispatch`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function claimNextHumanService(appId: string) {
  return authenticatedRequestJson<ConversationSessionDto>(
    `${agentConversationApiBase}/queue/claim-next`,
    {
      method: "POST",
      body: JSON.stringify({ appId }),
    },
  );
}

export async function getActiveAgentSessions(appId: string) {
  return authenticatedRequestJson<ConversationSessionDto[]>(
    `${agentConversationApiBase}/active-sessions?appId=${encodeURIComponent(appId)}`,
  );
}

export async function getConversationSession(conversationSessionId: string) {
  return authenticatedRequestJson<ConversationSessionDto>(
    `${agentConversationApiBase}/${encodeURIComponent(conversationSessionId)}`,
  );
}

export async function getCustomerConversation(appId?: string) {
  const params = new URLSearchParams();
  if (appId) {
    params.set("appId", appId);
  }

  return customerAuthenticatedRequestJson<ConversationSessionDto>(
    `${customerConversationApiBase}/session${params.size > 0 ? `?${params.toString()}` : ""}`,
  );
}

export async function getConversationMessages(
  conversationSessionId: string,
  options: GetConversationMessagesOptions = {},
) {
  const params = new URLSearchParams();
  params.set("pageSize", String(options.pageSize ?? 50));
  params.set("direction", options.direction === "forward" ? "Forward" : "Backward");

  if (typeof options.startMessageId === "number" && options.startMessageId > 0) {
    params.set("startMessageId", String(options.startMessageId));
  }

  const basePath = options.useCustomerAuth ? customerConversationApiBase : agentConversationApiBase;
  const path = `${basePath}/${encodeURIComponent(conversationSessionId)}/messages?${params.toString()}`;

  if (options.useCustomerAuth) {
    return customerAuthenticatedRequestJson<PagedResultDto<ConversationMessageDto>>(path);
  }

  return authenticatedRequestJson<PagedResultDto<ConversationMessageDto>>(path);
}

export async function sendAgentMessage(payload: SendAgentMessagePayload) {
  return authenticatedRequestJson<ConversationMessageDto>(
    `${agentConversationApiBase}/messages`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function endConversationService(conversationSessionId: string, endType: ServiceEndType, endReasonType?: ServiceEndReasonType, endReasonContent?: string, useCustomerAuth = false) {
  const basePath = useCustomerAuth ? customerConversationApiBase : agentConversationApiBase;
  const body: Record<string, unknown> = { endType };
  if (endReasonType !== undefined) {
    body.endReasonType = endReasonType;
  }
  if (endReasonContent !== undefined) {
    body.endReasonContent = endReasonContent;
  }

  if (useCustomerAuth) {
    return customerAuthenticatedRequestJson<ConversationSessionDto>(
      `${basePath}/${encodeURIComponent(conversationSessionId)}/end-service`,
      {
        method: "POST",
        body: JSON.stringify(body),
      },
    );
  }

  return authenticatedRequestJson<ConversationSessionDto>(
    `${basePath}/${encodeURIComponent(conversationSessionId)}/end-service`,
    {
      method: "POST",
      body: JSON.stringify(body),
    },
  );
}

export async function getConversationServiceRecords(conversationSessionId: string) {
  return authenticatedRequestJson<ConversationServiceRecordDto[]>(
    `${agentConversationApiBase}/${encodeURIComponent(conversationSessionId)}/service-records`,
  );
}

export async function getAppConversationSessions(appId: string, status?: string, page = 1, pageSize = 20) {
  const params = new URLSearchParams({
    appId,
    page: String(page),
    pageSize: String(pageSize),
  });

  if (status) params.set("status", status);

  return authenticatedRequestJson<PagedResultDto<ConversationSessionListItemDto>>(
    `${agentConversationApiBase}/sessions?${params.toString()}`,
  );
}

export async function getAppConversationServiceRecords(appId: string) {
  return authenticatedRequestJson<PagedResultDto<ConversationServiceRecordDto>>(
    `${agentConversationApiBase}/service-records?appId=${encodeURIComponent(appId)}`,
  );
}

export async function getAppConversationServiceRecordsPaged(appId: string, page = 1, pageSize = 20) {
  const params = new URLSearchParams({
    appId,
    page: String(page),
    pageSize: String(pageSize),
  });

  return authenticatedRequestJson<PagedResultDto<ConversationServiceRecordDto>>(
    `${agentConversationApiBase}/service-records?${params.toString()}`,
  );
}

export async function getServiceRecordMessages(serviceRecordId: string, page = 1, pageSize = 20) {
  const params = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  });

  return authenticatedRequestJson<PagedResultDto<ConversationMessageDto>>(
    `${agentConversationApiBase}/service-records/${encodeURIComponent(serviceRecordId)}/messages?${params.toString()}`,
  );
}

export async function analyzeConversationMessage(payload: AnalyzeConversationMessagePayload) {
  return authenticatedRequestJson<AiAnalysisResultDto>(
    `${agentConversationApiBase}/ai/analyze`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function analyzeConversationMessageStream(
  payload: AnalyzeConversationMessagePayload,
  onChunk: (chunk: StreamChunkDto) => void,
): Promise<void> {
  const tokens = await ensureSessionTokens();
  if (!tokens?.accessToken) {
    throw new ApiError("需要身份验证", 401, null);
  }

  try {
    await doAnalyzeStream(payload, tokens.accessToken, onChunk);
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      const refreshed = await refreshSessionTokens();
      if (refreshed?.accessToken) {
        await doAnalyzeStream(payload, refreshed.accessToken, onChunk);
        return;
      }
      clearSessionTokens();
    }
    throw error;
  }
}

async function doAnalyzeStream(
  payload: AnalyzeConversationMessagePayload,
  accessToken: string,
  onChunk: (chunk: StreamChunkDto) => void,
): Promise<void> {
  const response = await fetch(buildUrl(`${agentConversationApiBase}/ai/analyze/stream`), {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${accessToken}`,
    },
    body: JSON.stringify(payload),
  });

  if (!response.ok) {
    throw new ApiError("流请求失败", response.status, null);
  }

  const reader = response.body?.getReader();
  if (!reader) {
    throw new Error("无法读取响应内容");
  }

  const decoder = new TextDecoder();
  let buffer = "";

  while (true) {
    const { done, value } = await reader.read();
    if (done) break;

    buffer += decoder.decode(value, { stream: true });

    const lines = buffer.split("\n");
    buffer = lines.pop() ?? "";

    for (const line of lines) {
      const trimmed = line.trim();
      if (trimmed.startsWith("data: ")) {
        try {
          onChunk(JSON.parse(trimmed.slice(6)) as StreamChunkDto);
        } catch {
          // skip malformed chunk
        }
      }
    }
  }
}

export function buildConversationWorkspacePath(
  applicationId: string,
  conversationSessionId: string,
  customerId?: string,
  appId?: string,
) {
  const params = new URLSearchParams();

  if (customerId) {
    params.set("customerId", customerId);
  }

  if (appId) {
    params.set("appId", appId);
  }

  const basePath = `/app/${encodeURIComponent(applicationId)}/conversations/workspace/${encodeURIComponent(conversationSessionId)}`;
  return params.size > 0 ? `${basePath}?${params.toString()}` : basePath;
}

export function formatConversationAccessState(accessState: ConversationAccessState) {
  if (accessState === 1) {
    return "排队中";
  }

  if (accessState === 2) {
    return "接待中";
  }

  return "未接入";
}

export function conversationAccessStateTone(accessState: ConversationAccessState): "warning" | "info" | "success" {
  if (accessState === 1) {
    return "warning";
  }

  if (accessState === 2) {
    return "info";
  }

  return "success";
}

export function formatConversationSessionStatus(status: ConversationSessionStatus) {
  return status === 1 ? "已结束" : "进行中";
}

export function conversationSessionStatusTone(status: ConversationSessionStatus): "danger" | "success" {
  return status === 1 ? "danger" : "success";
}

export function formatServiceEndType(endType?: ServiceEndType | null) {
  if (endType === 0) {
    return "客户结束";
  }

  if (endType === 1) {
    return "客服结束";
  }

  if (endType === 2) {
    return "系统结束";
  }

  return "进行中";
}

export function formatServiceEndReasonType(endReasonType?: ServiceEndReasonType | null) {
  switch (endReasonType) {
    case 0:
      return "客户主动结束";
    case 1:
      return "客服服务完成结束";
    case 2:
      return "客服等待无回应结束";
    case 3:
      return "客户不在线";
    default:
      return "未知";
  }
}

export function formatConversationParticipantType(senderType: ConversationParticipantType) {
  if (senderType === 0) {
    return "系统";
  }

  if (senderType === 1) {
    return "客服";
  }

  return "客户";
}

export function parseConversationMessageContent(messageContent: string): ConversationMessageContentDto {
  const parsed = JSON.parse(messageContent) as Partial<ConversationMessageContentDto>;
  const messageType = typeof parsed.messageType === "string" ? parsed.messageType : "text";
  const content = parsed.content ?? "";

  // LLM 回复统一存储为 {messageType:"text", content:"..."}，插件消息的 JSON
  // 被序列化成字符串嵌在 content 中，需要二次解析以路由到对应插件。
  if (messageType === "text" && typeof content === "string") {
    try {
      const nested = JSON.parse(content);
      if (nested && typeof nested === "object") {
        const nestedType = typeof nested.type === "string" ? nested.type : typeof nested.messageType === "string" ? nested.messageType : null;
        if (nestedType) {
          return {
            messageType: nestedType,
            content: nested.content ?? nested,
          };
        }
      }
    } catch {
      // content 是普通文本，不是嵌套 JSON，按原样渲染
    }
  }

  return { messageType, content };
}

export function isConversationSystemTipMessage(message: ConversationMessageDto) {
  return parseConversationMessageContent(message.messageContent).messageType.startsWith("system-tip");
}

export function applyConversationSessionStateFromMessage(
  session: ConversationSessionDto,
  message: ConversationMessageDto,
) {
  const { messageType } = parseConversationMessageContent(message.messageContent);

  switch (messageType) {
    case "system-tip-human-ordering":
      return {
        ...session,
        accessState: 1 as ConversationAccessState,
        status: 0 as ConversationSessionStatus,
      };
    case "system-tip-human-servicing":
      return {
        ...session,
        accessState: 2 as ConversationAccessState,
        status: 0 as ConversationSessionStatus,
      };
    case "system-tip-human-service-ended":
      return {
        ...session,
        accessState: 0 as ConversationAccessState,
        agentUserId: "",
      };
    case "system-tip-conversation-ended":
      return {
        ...session,
        accessState: 0 as ConversationAccessState,
        agentUserId: "",
        status: 1 as ConversationSessionStatus,
      };
    default:
      return session;
  }
}

export async function sendCustomerMessage(payload: SendCustomerMessagePayload, useCustomerAuth = false) {
  if (useCustomerAuth) {
    return customerAuthenticatedRequestJson<ConversationMessageDto>(
      `${customerConversationApiBase}/messages`,
      {
        method: "POST",
        body: JSON.stringify(payload),
      },
    );
  }

  return authenticatedRequestJson<ConversationMessageDto>(
    `${customerConversationApiBase}/messages`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function requestHumanServiceByCustomer(
  payload: RequestHumanServicePayload,
  useCustomerAuth = false,
) {
  if (useCustomerAuth) {
    return customerAuthenticatedRequestJson<HumanServiceQueueEntryDto>(
      `${customerConversationApiBase}/request-human-service`,
      {
        method: "POST",
        body: JSON.stringify(payload),
      },
    );
  }

  return authenticatedRequestJson<HumanServiceQueueEntryDto>(
    `${customerConversationApiBase}/request-human-service`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export type ConversationPluginDto = {
  id: string;
  appId: string;
  name: string;
  description?: string;
  prompt?: string;
  sourceCode: string;
  messageTypes: string[];
  isEnabled: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type ConversationPluginSummaryDto = {
  id: string;
  appId: string;
  name: string;
  description?: string;
  messageTypes: string[];
  isEnabled: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type ConversationPluginSourceDto = {
  id: string;
  sourceCode: string;
};

export type CreateConversationPluginPayload = {
  appId: string;
  name: string;
  description?: string;
  prompt?: string;
  sourceCode: string;
  messageTypes: string[];
};

export type UpdateConversationPluginPayload = {
  name: string;
  description?: string;
  prompt?: string;
  sourceCode: string;
  messageTypes: string[];
  isEnabled: boolean;
};

export async function getConversationPlugins(appId: string) {
  return authenticatedRequestJson<ConversationPluginSummaryDto[]>(
    `/conversation-service/api/ConversationPlugins?appId=${encodeURIComponent(appId)}`,
  );
}

export async function getAllConversationPlugins(appId: string) {
  return authenticatedRequestJson<ConversationPluginSummaryDto[]>(
    `/conversation-service/api/ConversationPlugins?appId=${encodeURIComponent(appId)}&includeDisabled=true`,
  );
}

export async function getConversationPluginSources(appId: string) {
  return authenticatedRequestJson<ConversationPluginSourceDto[]>(
    `/conversation-service/api/ConversationPlugins/sources?appId=${encodeURIComponent(appId)}`,
  );
}

export async function getConversationPluginSourcesByCustomer(appId: string) {
  return customerAuthenticatedRequestJson<ConversationPluginSourceDto[]>(
    `/conversation-service/api/ConversationPlugins/sources?appId=${encodeURIComponent(appId)}`,
  );
}

export async function getConversationPlugin(id: string) {
  return authenticatedRequestJson<ConversationPluginDto>(
    `/conversation-service/api/ConversationPlugins/${encodeURIComponent(id)}`,
  );
}

export async function createConversationPlugin(payload: CreateConversationPluginPayload) {
  return authenticatedRequestJson<ConversationPluginDto>(
    `/conversation-service/api/ConversationPlugins`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}

export async function updateConversationPlugin(id: string, payload: UpdateConversationPluginPayload) {
  return authenticatedRequestJson<ConversationPluginDto>(
    `/conversation-service/api/ConversationPlugins/${encodeURIComponent(id)}`,
    {
      method: "PUT",
      body: JSON.stringify(payload),
    },
  );
}

export type UpdatePluginStatusPayload = {
  isEnabled: boolean;
};

export async function deleteConversationPlugin(id: string) {
  return authenticatedRequestJson<void>(
    `/conversation-service/api/ConversationPlugins/${encodeURIComponent(id)}`,
    { method: "DELETE" },
  );
}

export async function updateConversationPluginStatus(id: string, payload: UpdatePluginStatusPayload) {
  return authenticatedRequestJson<ConversationPluginDto>(
    `/conversation-service/api/ConversationPlugins/${encodeURIComponent(id)}/status`,
    {
      method: "PATCH",
      body: JSON.stringify(payload),
    },
  );
}

export async function updateConversationReadState(payload: UpdateReadStatePayload, useCustomerAuth = false) {
  const basePath = useCustomerAuth ? customerConversationApiBase : agentConversationApiBase;
  if (useCustomerAuth) {
    return customerAuthenticatedRequestJson<ConversationReadStateDto>(
      `${basePath}/read-state`,
      {
        method: "POST",
        body: JSON.stringify(payload),
      },
    );
  }

  return authenticatedRequestJson<ConversationReadStateDto>(
    `${basePath}/read-state`,
    {
      method: "POST",
      body: JSON.stringify(payload),
    },
  );
}