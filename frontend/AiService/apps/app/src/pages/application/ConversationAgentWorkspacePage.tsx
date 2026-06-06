import { type FormEvent, useEffect, useRef, useState } from "react";
import { HubConnectionState } from "@microsoft/signalr";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";

import { Button, Card, StatusBadge, SkeletonTextBlock } from "@aiservice/ui";

import { useAuth } from "../../auth/AuthProvider";
import {
  analyzeConversationMessage,
  endConversationService,
  formatConversationParticipantType,
  getConversationMessages,
  getConversationServiceRecords,
  getConversationSession,
  parseConversationMessageContent,
  isConversationSystemTipMessage,
  sendAgentMessage,
  ConversationMessageType,
  type ConversationMessageDto,
  type ConversationRealtimeEvent,
  type ConversationServiceRecordDto,
  type ConversationSessionDto,
  type ServiceEndReasonType,
} from "../../features/conversation/api";
import {
  createAgentConversationConnection,
  disposeAgentConversationConnection,
} from "../../lib/agent-conversation-signalr";
import { usePluginManager } from "../../plugins/usePluginManager";
import { pluginEventBus } from "../../plugins/plugin-event-bus";
import { PluginMessageContent } from "../../plugins/message-renderer";
import { MixedContentRenderer, parseMixedContent } from "../../plugins/mixed-content-renderer";
import { ComposerInput } from "../../plugins/composer-input";
import type { ComposerInputHandle } from "../../plugins/composer-input";
import { resolveErrorMessage } from "../../lib/error-message";

function formatDateTime(value?: string | null) {
  if (!value) {
    return "暂无";
  }

  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

type AssistantPanelMessageRole = "customer" | "agent" | "assistant";

type AssistantPanelMessage = {
  id: string;
  role: AssistantPanelMessageRole;
  content: string;
  timestampUtc: string;
  meta?: string;
  deliveryState?: "pending" | "failed";
};

function resolveAssistantPanelRoleFromSourceRole(sourceRole: 0 | 1 | 2): AssistantPanelMessageRole {
  if (sourceRole === 0) {
    return "customer";
  }

  if (sourceRole === 1) {
    return "agent";
  }

  return "assistant";
}

function createOptimisticAssistantPanelMessage(messageContent: string, sourceRole: 0 | 1 | 2): AssistantPanelMessage {
  return {
    id: `temp-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`,
    role: resolveAssistantPanelRoleFromSourceRole(sourceRole),
    content: messageContent,
    timestampUtc: new Date().toISOString(),
    deliveryState: "pending",
  };
}

function mergeAssistantPanelMessages(currentMessages: AssistantPanelMessage[], incomingMessages: AssistantPanelMessage[]) {
  const mapped = new Map<string, AssistantPanelMessage>();

  for (const message of currentMessages) {
    mapped.set(message.id, message);
  }

  for (const message of incomingMessages) {
    mapped.set(message.id, message);
  }

  return [...mapped.values()].sort((left, right) => {
    const timeDiff = new Date(left.timestampUtc).getTime() - new Date(right.timestampUtc).getTime();
    return timeDiff !== 0 ? timeDiff : left.id.localeCompare(right.id);
  });
}

function formatAssistantPanelRole(role: AssistantPanelMessageRole) {
  if (role === "customer") {
    return "客户消息";
  }

  if (role === "agent") {
    return "客服提问";
  }

  return "智能助手";
}

const markdownComponents = {
  p: ({ children }: { children?: React.ReactNode }) => <p className="mb-2 last:mb-0">{children}</p>,
  ul: ({ children }: { children?: React.ReactNode }) => <ul className="mb-2 list-disc pl-5 last:mb-0">{children}</ul>,
  ol: ({ children }: { children?: React.ReactNode }) => <ol className="mb-2 list-decimal pl-5 last:mb-0">{children}</ol>,
  li: ({ children }: { children?: React.ReactNode }) => <li className="mb-1 last:mb-0">{children}</li>,
  strong: ({ children }: { children?: React.ReactNode }) => <strong className="font-semibold">{children}</strong>,
  em: ({ children }: { children?: React.ReactNode }) => <em className="italic">{children}</em>,
  code: ({ children, className }: { children?: React.ReactNode; className?: string }) => (
    <code className={`rounded-sm bg-black/10 px-1 py-0.5 font-mono text-[12px] ${className ?? ""}`.trim()}>{children}</code>
  ),
  pre: ({ children }: { children?: React.ReactNode }) => <pre className="mb-2 overflow-x-auto rounded-sm bg-black/10 p-2 font-mono text-[12px] last:mb-0">{children}</pre>,
  a: ({ children, href }: { children?: React.ReactNode; href?: string }) => <a className="underline" href={href} rel="noreferrer" target="_blank">{children}</a>,
  blockquote: ({ children }: { children?: React.ReactNode }) => <blockquote className="mb-2 border-l-2 border-current/30 pl-3 opacity-90 last:mb-0">{children}</blockquote>,
};

export function ConversationAgentWorkspacePage() {
  const auth = useAuth();
  const navigate = useNavigate();
  const params = useParams();
  const applicationId = params.applicationId ?? "";
  const conversationSessionId = params.conversationSessionId ?? "";
  const [searchParams] = useSearchParams();
  const customerId = searchParams.get("customerId") ?? "";
  const searchAppId = searchParams.get("appId") ?? undefined;
  const [messages, setMessages] = useState<ConversationMessageDto[]>([]);
  const [serviceRecords, setServiceRecords] = useState<ConversationServiceRecordDto[]>([]);
  const [assistantMessages, setAssistantMessages] = useState<AssistantPanelMessage[]>([]);
  const [assistantDraft, setAssistantDraft] = useState("");
  const [loading, setLoading] = useState(true);
  const [loadingHistory, setLoadingHistory] = useState(false);
  const [hasOlderMessages, setHasOlderMessages] = useState(false);
  const [sending, setSending] = useState(false);
  const [ending, setEnding] = useState(false);
  const [analyzing, setAnalyzing] = useState(false);
  const [sessionStatus, setSessionStatus] = useState<{ accessState: 0 | 1 | 2; status: 0 | 1; agentUserId: string }>({
    accessState: 0,
    status: 0,
    agentUserId: "",
  });
  const [customerSession, setCustomerSession] = useState<ConversationSessionDto | null>(null);
  const [realtimeStatus, setRealtimeStatus] = useState<"idle" | "connecting" | "connected" | "reconnecting" | "disconnected">("idle");

  const { pluginManager: pluginManagerResult, loading: pluginsLoading } = usePluginManager(searchAppId);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const messageListRef = useRef<HTMLDivElement | null>(null);
  const assistantListRef = useRef<HTMLDivElement | null>(null);
  const shouldScrollToBottomRef = useRef(false);
  const shouldScrollAssistantToBottomRef = useRef(false);
  const historyRestoreRef = useRef<{ scrollHeight: number; scrollTop: number } | null>(null);
  const [composerEmpty, setComposerEmpty] = useState(true);
  const composerRef = useRef<ComposerInputHandle>(null);
  const shouldSyncLatestOnReconnectRef = useRef(false);
  const [selectingForAssistant, setSelectingForAssistant] = useState(false);
  const [selectedMessageIds, setSelectedMessageIds] = useState<Set<number>>(new Set());
  const [showEndReasonDialog, setShowEndReasonDialog] = useState(false);
  const [selectedEndReasonType, setSelectedEndReasonType] = useState<ServiceEndReasonType>(1);
  const [endReasonContent, setEndReasonContent] = useState("");
  const latestMessageIdRef = useRef<number | null>(null);

  useEffect(() => {
    document.title = customerId ? `客服工作台 - 客户 ${customerId}` : "客服工作台";
  }, [customerId]);

  function mergeMessages(currentMessages: ConversationMessageDto[], incomingMessages: ConversationMessageDto[]) {
    const mapped = new Map<number, ConversationMessageDto>();

    for (const message of currentMessages) {
      mapped.set(message.id, message);
    }

    for (const message of incomingMessages) {
      mapped.set(message.id, message);
    }

    return [...mapped.values()].sort((left, right) => left.id - right.id);
  }

  function applyWorkspaceStateFromMessage(
    currentSession: { accessState: 0 | 1 | 2; status: 0 | 1; agentUserId: string },
    message: ConversationMessageDto,
  ) {
    const { messageType } = parseConversationMessageContent(message.messageContent);

    switch (messageType) {
      case "system-tip-human-ordering":
        return {
          ...currentSession,
          accessState: 1 as const,
          status: 0 as const,
        };
      case "system-tip-human-servicing":
        return {
          ...currentSession,
          accessState: 2 as const,
          status: 0 as const,
        };
      case "system-tip-human-service-ended":
        return {
          ...currentSession,
          accessState: 0 as const,
          agentUserId: "",
        };
      case "system-tip-conversation-ended":
        return {
          ...currentSession,
          accessState: 0 as const,
          agentUserId: "",
          status: 1 as const,
        };
      default:
        return currentSession;
    }
  }

  function syncWorkspaceStateFromMessages(nextMessages: ConversationMessageDto[]) {
    setSessionStatus((currentSession) => nextMessages.reduce((nextSession, message) => applyWorkspaceStateFromMessage(nextSession, message), currentSession));
  }

  function updateLatestMessageId(nextMessages: ConversationMessageDto[]) {
    latestMessageIdRef.current = nextMessages[nextMessages.length - 1]?.id ?? null;
  }

  async function loadLatestMessages(options?: { scrollToBottom?: boolean }) {
    const result = await getConversationMessages(conversationSessionId, {
      direction: "backward",
      pageSize: 50,
    });

    setMessages(result.items);
    syncWorkspaceStateFromMessages(result.items);
    updateLatestMessageId(result.items);
    setHasOlderMessages(result.totalCount > result.items.length);

    if (options?.scrollToBottom !== false) {
      shouldScrollToBottomRef.current = true;
    }

    return result;
  }

  async function loadNewMessages(options?: { scrollToBottom?: boolean }) {
    const latestMessageId = latestMessageIdRef.current;
    if (!latestMessageId) {
      await loadLatestMessages(options);
      return;
    }

    const result = await getConversationMessages(conversationSessionId, {
      startMessageId: latestMessageId,
      direction: "forward",
      pageSize: 50,
    });

    if (result.items.length === 0) {
      return;
    }

    setMessages((currentMessages) => {
      const nextMessages = mergeMessages(currentMessages, result.items);
      syncWorkspaceStateFromMessages(nextMessages);
      updateLatestMessageId(nextMessages);
      return nextMessages;
    });

    if (options?.scrollToBottom !== false) {
      shouldScrollToBottomRef.current = true;
    }
  }

  async function loadOlderMessages() {
    const oldestMessageId = messages[0]?.id;
    if (!oldestMessageId) {
      return;
    }

    const container = messageListRef.current;
    if (container) {
      historyRestoreRef.current = {
        scrollHeight: container.scrollHeight,
        scrollTop: container.scrollTop,
      };
    }

    setLoadingHistory(true);
    setErrorMessage(null);

    try {
      const result = await getConversationMessages(conversationSessionId, {
        startMessageId: oldestMessageId,
        direction: "backward",
        pageSize: 50,
      });

      setMessages((currentMessages) => {
        const nextMessages = mergeMessages(currentMessages, result.items);
        updateLatestMessageId(nextMessages);
        return nextMessages;
      });
      setHasOlderMessages(result.totalCount > result.items.length);
    } catch (error) {
      historyRestoreRef.current = null;
      setErrorMessage(resolveErrorMessage(error, "加载更早消息失败，请稍后重试。"));
    } finally {
      setLoadingHistory(false);
    }
  }

  async function loadWorkspace() {
    if (!applicationId || !conversationSessionId) {
      setErrorMessage("缺少应用或会话标识，无法加载客服工作台。");
      setLoading(false);
      return;
    }

    setLoading(true);
    setErrorMessage(null);

    try {
      const [messageResult, records, session] = await Promise.all([
        getConversationMessages(conversationSessionId, {
          direction: "backward",
          pageSize: 50,
        }),
        getConversationServiceRecords(conversationSessionId),
        getConversationSession(conversationSessionId).catch(() => null),
      ]);

      setMessages(messageResult.items);
      syncWorkspaceStateFromMessages(messageResult.items);
      updateLatestMessageId(messageResult.items);
      setHasOlderMessages(messageResult.totalCount > messageResult.items.length);
      setServiceRecords(records);
      setCustomerSession(session);
      shouldScrollToBottomRef.current = true;
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "客服工作台加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadWorkspace();
  }, [applicationId, conversationSessionId]);

  useEffect(() => {
    setAssistantMessages([]);
    setAssistantDraft("");
    setSelectingForAssistant(false);
    setSelectedMessageIds(new Set());
    latestMessageIdRef.current = null;
  }, [applicationId, conversationSessionId]);

  useEffect(() => {
    const container = messageListRef.current;
    if (!container || loading) {
      return;
    }

    const frameId = window.requestAnimationFrame(() => {
      if (historyRestoreRef.current) {
        const { scrollHeight, scrollTop } = historyRestoreRef.current;
        container.scrollTop = container.scrollHeight - scrollHeight + scrollTop;
        historyRestoreRef.current = null;
        return;
      }

      if (shouldScrollToBottomRef.current) {
        container.scrollTop = container.scrollHeight;
        shouldScrollToBottomRef.current = false;
      }
    });

    return () => {
      window.cancelAnimationFrame(frameId);
    };
  }, [messages, loading]);

  useEffect(() => {
    const container = assistantListRef.current;
    if (!container) {
      return;
    }

    const frameId = window.requestAnimationFrame(() => {
      if (shouldScrollAssistantToBottomRef.current) {
        container.scrollTop = container.scrollHeight;
        shouldScrollAssistantToBottomRef.current = false;
      }
    });

    return () => {
      window.cancelAnimationFrame(frameId);
    };
  }, [assistantMessages]);

  useEffect(() => {
    const handler = (action: string, data: unknown) => {
      if (action === "insert-content" && typeof data === "string") {
        composerRef.current?.setContent(data);
      }
    };
    pluginEventBus.on("insert-content", handler);
    return () => {
      pluginEventBus.off("insert-content", handler);
    };
  }, []);

  useEffect(() => {
    if (!applicationId || !conversationSessionId) {
      return;
    }

    let disposed = false;
    const abortController = new AbortController();
    setRealtimeStatus("connecting");

    const connectionPromise = createAgentConversationConnection({
      appId: applicationId,
      conversationSessionId,
      signal: abortController.signal,
      onMessage: (payload: string) => {
        if (disposed) return;

        try {
          const event = JSON.parse(payload) as ConversationRealtimeEvent;
          if (event.type === ConversationMessageType.SystemStatusCustomerOnline) {
            setCustomerSession((prev) => prev ? { ...prev, isCustomerOnline: true } : prev);
            return;
          }
          if (event.type === ConversationMessageType.SystemStatusCustomerOffline) {
            setCustomerSession((prev) => prev ? { ...prev, isCustomerOnline: false } : prev);
            return;
          }
        } catch {
          // payload is not JSON, ignore
        }

        void loadNewMessages({ scrollToBottom: true });
      },
      onStateChange: (state) => {
        if (disposed) {
          return;
        }

        if (state === HubConnectionState.Connected) {
          setRealtimeStatus("connected");
          if (shouldSyncLatestOnReconnectRef.current) {
            shouldSyncLatestOnReconnectRef.current = false;
            void loadNewMessages({ scrollToBottom: false });
          }
          return;
        }

        if (state === HubConnectionState.Reconnecting) {
          shouldSyncLatestOnReconnectRef.current = true;
          setRealtimeStatus("reconnecting");
          return;
        }

        if (state === HubConnectionState.Disconnected) {
          shouldSyncLatestOnReconnectRef.current = true;
          setRealtimeStatus("disconnected");
        }
      },
    });

    void connectionPromise.catch(() => {
      if (!disposed) {
        setRealtimeStatus("disconnected");
      }
    });

    return () => {
      disposed = true;
      abortController.abort();
      void connectionPromise.then(async (connection) => {
        if (disposed) {
          await disposeAgentConversationConnection(connection);
        }
      }).catch(() => {
        return;
      });
    };
  }, [applicationId, conversationSessionId]);

  async function handleSendMessage(messageContent: string) {
    if (!messageContent.trim()) {
      return;
    }

    setSending(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const sentMessage = await sendAgentMessage({
        conversationSessionId,
        messageContent,
      });
      composerRef.current?.clear();
      setSuccessMessage("客服消息已发送。");
      shouldScrollToBottomRef.current = true;
      setMessages((currentMessages) => {
        const nextMessages = mergeMessages(currentMessages, [sentMessage]);
        syncWorkspaceStateFromMessages(nextMessages);
        updateLatestMessageId(nextMessages);
        return nextMessages;
      });
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "发送客服消息失败，请稍后重试。"));
    } finally {
      setSending(false);
    }
  }

  async function handleEndService() {
    setShowEndReasonDialog(true);
  }

  async function confirmEndService() {
    setShowEndReasonDialog(false);
    setEnding(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await endConversationService(conversationSessionId, 1, selectedEndReasonType, endReasonContent || undefined);
      window.close();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "结束服务失败，请稍后重试。"));
    } finally {
      setEnding(false);
    }
  }

  function roleNameForQuote(senderType: number): string {
    if (senderType === 1) return "客服";
    if (senderType === 2) return "客户";
    return "系统";
  }

  function serializeContent(content: unknown): string {
    if (typeof content === "string") return content;
    if (content === null || content === undefined) return "";
    if (typeof content === "object") return JSON.stringify(content);
    return String(content);
  }

  /** 构建给前端插件渲染的 JSON 格式 */
  function buildQuoteMessageContent(selectedIds: Set<number>, inputText: string, allMessages: ConversationMessageDto[]): string {
    const quotes = allMessages
      .filter((m) => selectedIds.has(m.id))
      .map((m) => ({
        role: roleNameForQuote(m.senderType),
        content: serializeContent(parseConversationMessageContent(m.messageContent).content),
      }));

    return JSON.stringify({
      type: "quote-message",
      content: {
        input: inputText || undefined,
        quotes,
      },
    });
  }

  /** 构建发送给后端的纯文本格式 */
  function buildQuoteTextContent(selectedIds: Set<number>, inputText: string, allMessages: ConversationMessageDto[]): string {
    const quotedText = allMessages
      .filter((m) => selectedIds.has(m.id))
      .map((m) => {
        const role = roleNameForQuote(m.senderType);
        const rawContent = serializeContent(parseConversationMessageContent(m.messageContent).content);
        return `${role}：${rawContent}`;
      })
      .join("\n\n");

    const parts: string[] = [];
    if (inputText.trim()) {
      parts.push(`客服输入：\n${inputText.trim()}`);
    }
    if (quotedText) {
      parts.push(`引用内容：\n${quotedText}`);
    }
    return parts.join("\n\n");
  }

  async function handleAssistantSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const sourceRoleId = sessionStatus.agentUserId || auth.user?.email || auth.user?.account || undefined;
    const hasSelection = selectedMessageIds.size > 0;
    const hasInput = assistantDraft.trim().length > 0;

    if (!hasInput && !hasSelection) {
      setErrorMessage("请输入分析指令或选择对话内容。");
      return;
    }

    const displayContent = hasSelection
      ? buildQuoteMessageContent(selectedMessageIds, assistantDraft, messages)
      : assistantDraft;

    const apiContent = hasSelection
      ? buildQuoteTextContent(selectedMessageIds, assistantDraft, messages)
      : assistantDraft;

    // 将输入内容立即显示在助手对话框中，并清空输入框
    const userMessage = createOptimisticAssistantPanelMessage(displayContent, 1);
    const placeholderId = `pending-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`;
    const assistantPlaceholder: AssistantPanelMessage = {
      id: placeholderId,
      role: "assistant",
      content: "",
      timestampUtc: new Date().toISOString(),
      deliveryState: "pending",
    };

    shouldScrollAssistantToBottomRef.current = true;
    setAssistantMessages((prev) => mergeAssistantPanelMessages(prev, [userMessage, assistantPlaceholder]));
    setAssistantDraft("");
    setSelectingForAssistant(false);
    setSelectedMessageIds(new Set());

    setAnalyzing(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const result = await analyzeConversationMessage({
        conversationSessionId,
        messageContent: apiContent,
        sourceRole: 1,
        sourceRoleId,
      });

      shouldScrollAssistantToBottomRef.current = true;
      setAssistantMessages((prev) => {
        const filtered = prev.filter((m) => m.id !== placeholderId);
        return mergeAssistantPanelMessages(filtered, [
          {
            id: `assistant-out-${result.outputMessage.id}`,
            role: "assistant",
            content: result.outputMessage.messageContent,
            timestampUtc: result.outputMessage.createdAtUtc,
            meta: result.provider && result.model ? `${result.provider} / ${result.model}` : undefined,
          },
        ]);
      });
      setSuccessMessage("智能助手已回复。");
    } catch (error) {
      setAssistantMessages((prev) =>
        prev.map((msg) =>
          msg.id === placeholderId
            ? { ...msg, deliveryState: "failed" as const, meta: "发送失败" }
            : msg,
        ),
      );
      setErrorMessage(resolveErrorMessage(error, "AI 分析失败，请稍后重试。"));
    } finally {
      setAnalyzing(false);
    }
  }

  void serviceRecords[0];

  return (
    <div className="flex h-dvh w-full min-w-[1024px] overflow-hidden bg-canvas-subtle text-fg-default">
      <div className="flex min-h-0 flex-1 flex-col gap-4 p-4">
        <div className="grid min-h-0 flex-1 gap-4 grid-cols-[2fr_1fr]">
          {errorMessage || successMessage ? (
            <div className="col-span-2 space-y-2">
              {errorMessage ? (
                <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
                  {errorMessage}
                </div>
              ) : null}
              {successMessage ? (
                <div className="rounded-sm border border-[rgba(26,127,55,0.24)] bg-[rgba(26,127,55,0.08)] px-3 py-2 text-[12px] leading-5 text-success">
                  {successMessage}
                </div>
              ) : null}
            </div>
          ) : null}
          <Card className="flex h-full min-h-0 flex-col overflow-hidden p-4">
            <div className="flex items-center justify-between gap-3 border-b border-border-default pb-3">
              <div className="flex items-center gap-3 min-w-0">
                <h2 className="text-[16px] font-semibold text-fg-default whitespace-nowrap">客服工作台</h2>
                <span className="truncate text-[12px] text-fg-muted">{customerId ? `正在为 ${customerId} 服务` : "客服工作台"}</span>
                {customerSession ? (
                  <StatusBadge tone={customerSession.isCustomerOnline ? "success" : "neutral"}>
                    {customerSession.isCustomerOnline ? "客户在线" : "客户离线"}
                  </StatusBadge>
                ) : null}
              </div>
              <div className="flex items-center gap-2">
                <StatusBadge tone={realtimeStatus === "connected" ? "success" : realtimeStatus === "reconnecting" ? "warning" : realtimeStatus === "connecting" ? "info" : "danger"}>
                  {realtimeStatus === "connected"
                    ? "实时已连接"
                    : realtimeStatus === "reconnecting"
                      ? "实时重连中"
                      : realtimeStatus === "connecting"
                        ? "实时连接中"
                        : realtimeStatus === "disconnected"
                          ? "实时已断开"
                          : "实时未启动"}
                </StatusBadge>
                <StatusBadge tone="warning">{loading ? "加载中" : `${messages.length} 条消息`}</StatusBadge>
                <Button onClick={() => navigate(`/app/${applicationId}/conversations/active`)} variant="ghost">
                  返回列表
                </Button>
                <Button onClick={() => void loadWorkspace()} variant="primary">
                  刷新会话
                </Button>
              </div>
            </div>
            <div className="min-h-0 flex-1 overflow-hidden py-4">
              <div className="h-full overflow-y-auto pr-2" ref={messageListRef}>
                <div className="flex justify-center pb-3">
                  <Button disabled={loading || loadingHistory || !hasOlderMessages} onClick={() => void loadOlderMessages()} variant="ghost">
                    {loadingHistory ? "加载中..." : hasOlderMessages ? "加载更早消息" : "没有更早消息了"}
                  </Button>
                </div>
                <div className="space-y-3">
                {loading ? (
                  <SkeletonTextBlock lines={8} />
                ) : messages.length === 0 ? (
                  <div className="text-[13px] text-fg-muted">当前会话还没有消息记录。</div>
                ) : (
                  messages.map((message) => {
                    const parsedMessageContent = parseConversationMessageContent(message.messageContent);
                    const isSystemTip = isConversationSystemTipMessage(message);

                    if (isSystemTip) {
                      return (
                        <div className="flex justify-center" key={message.id}>
                          <div className="max-w-[70%] rounded-full border border-border-default bg-canvas-subtle px-3 py-1.5 text-center text-[12px] leading-5 text-fg-muted">
                            <span>{String(parsedMessageContent.content)}</span>
                            <span className="ml-2">{formatDateTime(message.sentAtUtc)}</span>
                          </div>
                        </div>
                      );
                    }

                    const isAgent = message.senderType === 1;
                    const isSystem = message.senderType === 0;

                    const isSelected = selectedMessageIds.has(message.id);

                    return (
                      <div className={`flex items-center gap-2 ${isAgent ? "justify-end" : "justify-start"}`} key={message.id}>
                        {selectingForAssistant && isAgent ? (
                          <input
                            checked={isSelected}
                            className="shrink-0 h-4 w-4 cursor-pointer accent-accent"
                            onChange={() => {
                              setSelectedMessageIds((prev) => {
                                const next = new Set(prev);
                                if (next.has(message.id)) {
                                  next.delete(message.id);
                                } else {
                                  next.add(message.id);
                                }
                                return next;
                              });
                            }}
                            type="checkbox"
                          />
                        ) : null}
                        <div
                          className={`max-w-[80%] rounded-md border px-3 py-2 relative ${
                            isSystem
                              ? "border-border-default bg-canvas-subtle text-fg-muted"
                              : isAgent
                                ? "border-[rgba(9,105,218,0.18)] bg-[rgba(9,105,218,0.08)] text-fg-default shadow-[inset_0_1px_0_rgba(255,255,255,0.35)]"
                                : "border-border-default bg-canvas-default text-fg-default"
                          } ${selectingForAssistant ? "cursor-pointer" : ""} ${isSelected ? "ring-2 ring-accent" : ""}`}
                          onClick={() => {
                            if (selectingForAssistant) {
                              setSelectedMessageIds((prev) => {
                                const next = new Set(prev);
                                if (next.has(message.id)) {
                                  next.delete(message.id);
                                } else {
                                  next.add(message.id);
                                }
                                return next;
                              });
                            }
                          }}
                        >
                          <div className={`text-[11px] font-semibold ${isAgent ? "text-[rgba(9,105,218,0.88)]" : "text-fg-muted"}`}>
                            {formatConversationParticipantType(message.senderType)}
                          </div>
                          <div className="mt-1 text-[13px] leading-6">
                            {parsedMessageContent.messageType === "text" && typeof parsedMessageContent.content === "string" ? (
                              <MixedContentRenderer
                                text={parsedMessageContent.content}
                                pluginManager={pluginManagerResult}
                                pluginsLoading={pluginsLoading}
                              />
                            ) : (
                              <PluginMessageContent
                                content={parsedMessageContent.content}
                                messageType={parsedMessageContent.messageType}
                                pluginManager={pluginManagerResult}
                                pluginsLoading={pluginsLoading}
                                rawContent={message.messageContent}
                              />
                            )}
                          </div>
                          <div className={`mt-2 text-[11px] ${isAgent ? "text-[rgba(9,105,218,0.72)]" : "text-fg-muted"}`}>
                            {formatDateTime(message.sentAtUtc)}
                          </div>
                        </div>
                        {selectingForAssistant && !isAgent ? (
                          <input
                            checked={isSelected}
                            className="shrink-0 h-4 w-4 cursor-pointer accent-accent"
                            onChange={() => {
                              setSelectedMessageIds((prev) => {
                                const next = new Set(prev);
                                if (next.has(message.id)) {
                                  next.delete(message.id);
                                } else {
                                  next.add(message.id);
                                }
                                return next;
                              });
                            }}
                            type="checkbox"
                          />
                        ) : null}
                      </div>
                    );
                  })
                )}
                </div>
              </div>
            </div>
            <div className="border-t border-border-default pt-3">
              <div className="rounded-lg border border-border-default bg-canvas-default transition focus-within:border-accent focus-within:ring-4 focus-within:ring-[rgba(9,105,218,0.3)]">
                <ComposerInput
                  ref={composerRef}
                  placeholder="输入客服回复内容"
                  pluginManager={pluginManagerResult}
                  pluginsLoading={pluginsLoading}
                  noBorder
                  onEmptyChange={setComposerEmpty}
                  onSubmit={(text) => { if (text.trim()) void handleSendMessage(text); }}
                />
                <div className="flex items-center justify-between px-3 pb-2">
                  <span className="text-[11px] text-fg-subtle">Enter 发送，Shift+Enter 换行</span>
                  <div className="flex items-center gap-2">
                    <Button disabled={ending || loading} onClick={() => void handleEndService()} type="button" variant="secondary">
                      {ending ? "结束中..." : "结束服务"}
                    </Button>
                    <Button
                      disabled={sending || composerEmpty}
                      onClick={() => {
                        const text = composerRef.current?.getValue() ?? "";
                        if (text.trim()) void handleSendMessage(text);
                      }}
                      title="回车发送"
                      type="button"
                      variant="primary"
                    >
                      {sending ? "发送中..." : "发送消息"}
                    </Button>
                  </div>
                </div>
              </div>
            </div>
          </Card>
          <Card className="flex min-h-0 h-full flex-col overflow-hidden p-4">
            <div className="flex items-center justify-between gap-3">
              <h2 className="text-[16px] font-semibold text-fg-default">智能助手</h2>
              <StatusBadge tone={analyzing ? "warning" : "success"}>{analyzing ? "分析中" : "待分析"}</StatusBadge>
            </div>
            <div className="mt-4 min-h-0 flex-1 overflow-hidden rounded-sm border border-border-default bg-canvas-subtle">
              <div className="h-full overflow-y-auto px-3 py-3" ref={assistantListRef}>
                <div className="space-y-3">
                  <div className="flex justify-start">
                    <div className="max-w-[92%] rounded-md border border-border-default bg-canvas-default px-3 py-2 text-fg-default">
                      <div className="text-[11px] font-semibold text-fg-muted">智能助手</div>
                      <div className="mt-1 text-[13px] leading-6">
                        <ReactMarkdown components={markdownComponents} remarkPlugins={[remarkGfm]}>
                          {"选择左侧对话内容或输入问题，让我帮助你分析客户诉求、组织回复或提炼关键信息。"}
                        </ReactMarkdown>
                      </div>
                    </div>
                  </div>
                {assistantMessages.length === 0 ? null : (
                  <>
                    {assistantMessages.map((message) => {
                      const isAssistant = message.role === "assistant";

                      return (
                        <div className="flex justify-start" key={message.id}>
                          <div
                            className={`max-w-[92%] rounded-md border px-3 py-2 ${
                              isAssistant
                                ? "border-border-default bg-[rgba(9,105,218,0.04)] text-fg-default"
                                : message.role === "customer"
                                  ? "border-border-default bg-canvas-default text-fg-default"
                                  : "border-border-default bg-[rgba(9,105,218,0.08)] text-fg-default"
                            }`}
                          >
                              <div className={`text-[11px] font-semibold ${
                                isAssistant
                                  ? "text-[rgba(9,105,218,0.88)]"
                                  : message.role === "agent"
                                    ? "text-[rgba(9,105,218,0.88)]"
                                    : "text-fg-muted"
                              }`}>
                                {formatAssistantPanelRole(message.role)}
                              </div>
                            <div className="mt-1 text-[13px] leading-6">
                              {(() => {
                                const segments = parseMixedContent(message.content);
                                return segments.map((segment, index) => {
                                  if (segment.type === "text") {
                                    return (
                                      <ReactMarkdown key={index} components={markdownComponents} remarkPlugins={[remarkGfm]}>
                                        {segment.content}
                                      </ReactMarkdown>
                                    );
                                  }

                                  if (segment.messageType === "quote-message") {
                                    return null;
                                  }

                                  const plugin = pluginManagerResult.getRenderer(segment.messageType);
                                  let rendered: React.ReactNode = null;

                                  if (!plugin) {
                                    if (pluginsLoading) {
                                      rendered = <div className="text-[12px] text-fg-subtle">卡片加载中...</div>;
                                    } else {
                                      rendered = <span className="whitespace-pre-wrap">{segment.rawContent}</span>;
                                    }
                                  } else {
                                    const renderable = {
                                      id: 0,
                                      type: segment.messageType,
                                      content: segment.content,
                                      rawContent: segment.rawContent,
                                    };
                                    const result = plugin.render(renderable, { onAction: () => {} });
                                    rendered = typeof result === "string"
                                      ? <div dangerouslySetInnerHTML={{ __html: result }} />
                                      : <>{result}</>;
                                  }

                                  return (
                                    <div key={index} className="mb-2">
                                      <div>{rendered}</div>
                                      <button
                                        className="mt-1 inline-flex items-center gap-1 rounded-sm border border-border-default px-2 py-1 text-[11px] text-accent transition hover:bg-canvas-subtle"
                                        onClick={() => {
                                          composerRef.current?.setContent(segment.rawContent);
                                        }}
                                        type="button"
                                      >
                                        发送给客户
                                      </button>
                                    </div>
                                  );
                                });
                              })()}
                            </div>
                            <div className={`mt-2 text-[11px] ${
                              isAssistant
                                ? "text-[rgba(9,105,218,0.72)]"
                                : message.role === "agent"
                                  ? "text-[rgba(9,105,218,0.72)]"
                                  : "text-fg-muted"
                            }`}>
                              {message.deliveryState === "pending" ? "发送中 · " : ""}
                              {message.meta ? `${message.meta} · ` : ""}
                              {formatDateTime(message.timestampUtc)}
                            </div>
                          </div>
                        </div>
                      );
                    })}
                  </>
                )}
                </div>
              </div>
            </div>
            <form className="mt-4 border-t border-border-default pt-3" onSubmit={handleAssistantSubmit}>
              {selectingForAssistant ? (
                <div className="mb-3 flex items-center justify-between rounded-sm border border-accent/30 bg-accent/5 px-3 py-2">
                  <span className="text-[12px] text-fg-muted">已选择 {selectedMessageIds.size} 条消息，点击消息可取消选择</span>
                  <button
                    className="text-[12px] text-accent hover:underline"
                    onClick={() => {
                      setSelectingForAssistant(false);
                      setSelectedMessageIds(new Set());
                    }}
                    type="button"
                  >
                    取消选择
                  </button>
                </div>
              ) : null}
              <div className="rounded-lg border border-border-default bg-canvas-default transition focus-within:border-accent focus-within:ring-4 focus-within:ring-[rgba(9,105,218,0.3)]">
                <textarea
                  className="block w-full resize-none border-0 bg-transparent px-3 pt-3 pb-1 text-[14px] text-fg-default outline-none focus:ring-0 placeholder:text-fg-muted"
                  onChange={(event) => setAssistantDraft(event.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === "Enter" && !e.shiftKey && !(e.ctrlKey || e.metaKey)) {
                      e.preventDefault();
                      e.currentTarget.form?.requestSubmit();
                    }
                  }}
                  placeholder="输入给 智能助手的分析指令或补充问题"
                  value={assistantDraft}
                />
                <div className="flex flex-wrap items-center justify-end gap-2 px-3 pb-2">
                    <Button
                      disabled={analyzing || loading || (!assistantDraft.trim() && selectedMessageIds.size === 0)}
                      title="回车发送"
                      type="submit"
                      variant="primary"
                    >
                      {analyzing ? "分析中..." : "发送给助手"}
                    </Button>
                    <Button
                      onClick={() => {
                        setSelectingForAssistant((prev) => {
                          if (prev) {
                            setSelectedMessageIds(new Set());
                          }
                          return !prev;
                        });
                      }}
                      type="button"
                      variant={selectingForAssistant ? "secondary" : "ghost"}
                    >
                      {selectingForAssistant ? "取消选择" : "选择对话内容发送"}
                    </Button>
                    <Button onClick={() => setAssistantMessages([])} type="button" variant="ghost">
                      清空对话
                    </Button>
                  </div>
              </div>
            </form>
          </Card>
        </div>
      </div>
      {showEndReasonDialog ? (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40" onClick={() => setShowEndReasonDialog(false)}>
          <div onClick={(e: React.MouseEvent) => e.stopPropagation()}>
          <Card className="w-[420px] p-6 shadow-xl">
            <h3 className="mb-4 text-[16px] font-semibold text-fg-default">选择结束原因</h3>
            <div className="space-y-2">
              {([
                { value: 1 as ServiceEndReasonType, label: "客服服务完成结束" },
                { value: 2 as ServiceEndReasonType, label: "客服等待无回应结束" },
                { value: 3 as ServiceEndReasonType, label: "客户不在线" },
              ]).map((item) => (
                <label
                  key={item.value}
                  className={`flex cursor-pointer items-center gap-3 rounded-sm border px-4 py-3 text-[13px] transition ${
                    selectedEndReasonType === item.value
                      ? "border-accent bg-accent/5 text-fg-default"
                      : "border-border-default bg-canvas-default text-fg-muted hover:border-accent/50"
                  }`}
                >
                  <input
                    checked={selectedEndReasonType === item.value}
                    className="accent-accent"
                    name="endReasonType"
                    onChange={() => setSelectedEndReasonType(item.value)}
                    type="radio"
                  />
                  {item.label}
                </label>
              ))}
            </div>
            <textarea
              className="mt-4 min-h-[60px] w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
              onChange={(e) => setEndReasonContent(e.target.value)}
              placeholder="补充说明（可选）"
              value={endReasonContent}
            />
            <div className="mt-4 flex justify-end gap-3">
              <Button onClick={() => setShowEndReasonDialog(false)} variant="secondary">
                取消
              </Button>
              <Button disabled={ending} onClick={() => void confirmEndService()} variant="primary">
                {ending ? "结束中..." : "确认结束"}
              </Button>
            </div>
          </Card>
          </div>
        </div>
      ) : null}
    </div>
  );
}