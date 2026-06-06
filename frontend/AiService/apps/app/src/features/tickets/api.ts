import { authenticatedRequestJson } from "../../lib/http";

export type TicketStatus = "PendingAutoDispatch" | "PendingManualDispatch" | "PendingProcess" | "Processing" | "Processed" | "Closed" | "Cancelled";

export type TicketPriority = "Low" | "Medium" | "High" | "Urgent";

export type TicketContentType = "PlainText" | "FormData" | "Custom";

export type TicketListItemDto = {
  id: string;
  ticketNumber: string;
  appId: string;
  title: string;
  status: string;
  priority: string;
  assignedAgentUserId: string | null;
  assignedAgentName: string | null;
  createdAtUtc: string;
  replyCount: number;
};

export type TicketReplyDto = {
  id: string;
  content: string | null;
  note: string | null;
  agentUserId: string;
  isFromSystem: boolean;
  createdAtUtc: string;
};

export type TicketDto = TicketListItemDto & {
  content: string;
  contentType: string;
  customerId: string | null;
  replies: TicketReplyDto[];
};

export type PagedResultDto<T> = {
  totalCount: number;
  items: T[];
};

const BASE = "/ticket-service/api/app";

export async function getTickets(appId: string, status?: string, page = 1, pageSize = 20) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (status) params.set("status", status);
  return authenticatedRequestJson<PagedResultDto<TicketListItemDto>>(
    `${BASE}/${encodeURIComponent(appId)}/tickets?${params}`,
  );
}

export async function getMyTickets(appId: string, status?: string, page = 1, pageSize = 20) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (status) params.set("status", status);
  return authenticatedRequestJson<PagedResultDto<TicketListItemDto>>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/my?${params}`,
  );
}

export async function getPendingDispatchTickets(appId: string, page = 1, pageSize = 20) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  return authenticatedRequestJson<PagedResultDto<TicketListItemDto>>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/pending-dispatch?${params}`,
  );
}

export async function getTicket(appId: string, ticketId: string) {
  return authenticatedRequestJson<TicketDto>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/${encodeURIComponent(ticketId)}`,
  );
}

export async function acceptTicket(appId: string, ticketId: string) {
  return authenticatedRequestJson<TicketDto>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/${encodeURIComponent(ticketId)}/accept`,
    { method: "POST" },
  );
}

export async function processTicket(appId: string, ticketId: string, replyContent: string) {
  return authenticatedRequestJson<TicketDto>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/${encodeURIComponent(ticketId)}/process`,
    {
      method: "POST",
      body: JSON.stringify({ replyContent }),
    },
  );
}

export async function addTicketReply(appId: string, ticketId: string, content?: string, note?: string) {
  return authenticatedRequestJson<TicketDto>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/${encodeURIComponent(ticketId)}/reply`,
    {
      method: "POST",
      body: JSON.stringify({ content, note }),
    },
  );
}

export async function closeTicket(appId: string, ticketId: string) {
  return authenticatedRequestJson<TicketDto>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/${encodeURIComponent(ticketId)}/close`,
    { method: "POST" },
  );
}

export async function cancelTicket(appId: string, ticketId: string) {
  return authenticatedRequestJson<TicketDto>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/${encodeURIComponent(ticketId)}/cancel`,
    { method: "POST" },
  );
}

export async function manualDispatchTicket(appId: string, ticketId: string, agentUserId: string) {
  return authenticatedRequestJson<TicketDto>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/${encodeURIComponent(ticketId)}/dispatch?agentUserId=${encodeURIComponent(agentUserId)}`,
    { method: "POST" },
  );
}

export async function setAutoDispatch(appId: string, ticketId: string) {
  return authenticatedRequestJson<TicketDto>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/${encodeURIComponent(ticketId)}/set-auto-dispatch`,
    { method: "POST" },
  );
}

export async function searchTickets(appId: string, ticketNumber: string) {
  return authenticatedRequestJson<TicketDto | null>(
    `${BASE}/${encodeURIComponent(appId)}/tickets/search?ticketNumber=${encodeURIComponent(ticketNumber)}`,
  );
}

export const TICKET_STATUS_LABELS: Record<string, string> = {
  PendingAutoDispatch: "待自动分派",
  PendingManualDispatch: "待手工分派",
  PendingProcess: "待处理",
  Processing: "处理中",
  Processed: "已处理",
  Closed: "已关闭",
  Cancelled: "已取消",
};

export const TICKET_PRIORITY_LABELS: Record<string, string> = {
  Low: "低",
  Medium: "中",
  High: "高",
  Urgent: "紧急",
};

export function ticketStatusTone(status: string): "neutral" | "warning" | "success" | "info" | "danger" {
  switch (status) {
    case "PendingAutoDispatch":
    case "PendingManualDispatch":
    case "PendingProcess":
      return "warning";
    case "Processing":
      return "info";
    case "Processed":
      return "success";
    case "Closed":
      return "neutral";
    case "Cancelled":
      return "danger";
    default:
      return "neutral";
  }
}

export function ticketPriorityTone(priority: string): "neutral" | "warning" | "danger" {
  switch (priority) {
    case "Urgent":
      return "danger";
    case "High":
      return "warning";
    default:
      return "neutral";
  }
}
