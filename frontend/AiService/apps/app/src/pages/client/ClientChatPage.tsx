import { type FormEvent, useEffect, useRef, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { HubConnection, HubConnectionState } from "@microsoft/signalr";

import { Button, StatusBadge, SkeletonTextBlock } from "@aiservice/ui";

import { useCustomerAuth } from "../../auth/CustomerAuthProvider";
import {
  applyConversationSessionStateFromMessage,
  getCustomerConversation,
  getConversationMessages,
  isConversationSystemTipMessage,
  parseConversationMessageContent,
  requestHumanServiceByCustomer,
  sendCustomerMessage,
  type ConversationRealtimeEvent,
  type ConversationMessageDto,
  type ConversationSessionDto,
  updateConversationReadState,
} from "../../features/conversation/api";
import { resolveErrorMessage } from "../../lib/error-message";
import {
  createCustomerConversationConnection,
  disposeCustomerConversationConnection,
} from "../../lib/customer-conversation-signalr";
import { usePluginManager } from "../../plugins/usePluginManager";
import { pluginEventBus } from "../../plugins/plugin-event-bus";
import { PluginMessageContent } from "../../plugins/message-renderer";
import { MixedContentRenderer } from "../../plugins/mixed-content-renderer";

function formatDateTime(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

function parseRealtimeEvent(payload: string): ConversationRealtimeEvent | null {
  try {
    return JSON.parse(payload) as ConversationRealtimeEvent;
  } catch {
    return null;
  }
}

interface ClientMessage extends ConversationMessageDto {
  _sendError?: boolean;
  _sending?: boolean;
  _localId?: string;
}

export function ClientChatPage() {
  const auth = useCustomerAuth();
  const navigate = useNavigate();
  const params = useParams();
  const appId = params.appId ?? "";
  const [session, setSession] = useState<ConversationSessionDto | null>(null);
  const [messages, setMessages] = useState<ClientMessage[]>([]);
  const [loading, setLoading] = useState(true);
  const [sending, setSending] = useState(false);
  const [requestingHuman, setRequestingHuman] = useState(false);
  const [loadingHistory, setLoadingHistory] = useState(false);
  const [hasOlderMessages, setHasOlderMessages] = useState(false);
  const [draft, setDraft] = useState("");
  const [realtimeStatus, setRealtimeStatus] = useState<"idle" | "connecting" | "connected" | "reconnecting" | "disconnected">("idle");
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const messageListRef = useRef<HTMLDivElement | null>(null);
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const formRef = useRef<HTMLFormElement>(null);
  const shouldScrollToBottomRef = useRef(false);
  const historyRestoreRef = useRef<{ scrollHeight: number; scrollTop: number } | null>(null);
  const shouldSyncLatestOnReconnectRef = useRef(false);
  const handledServiceEndedRef = useRef(false);
  const latestSyncedMessageIdRef = useRef<number | undefined>(undefined);

  const { pluginManager: pluginManagerResult, loading: pluginsLoading } = usePluginManager(appId || undefined, true);

  const isHumanServiceUnavailable = session?.accessState === 1 || session?.accessState === 2;

  function mergeMessages(currentMessages: ClientMessage[], incomingMessages: ConversationMessageDto[]): ClientMessage[] {
    const mapped = new Map<number, ClientMessage>();

    for (const message of currentMessages) {
      mapped.set(message.id, message);
    }

    for (const message of incomingMessages) {
      mapped.set(message.id, message);
    }

    return [...mapped.values()].sort((left, right) => {
      // Negative IDs (local-only messages) sort to the end
      if (left.id < 0 && right.id >= 0) return 1;
      if (right.id < 0 && left.id >= 0) return -1;
      return left.id - right.id;
    });
  }

  function syncSessionStateFromMessages(nextMessages: ConversationMessageDto[]) {
    const lastMsg = nextMessages[nextMessages.length - 1];
    if (lastMsg && lastMsg.id > 0) {
      latestSyncedMessageIdRef.current = lastMsg.id;
    }

    setSession((currentSession) => {
      if (!currentSession) {
        return currentSession;
      }

      return nextMessages.reduce((nextSession, message) => applyConversationSessionStateFromMessage(nextSession, message), currentSession);
    });
  }

  function handleServiceEnded(reason: "customer" | "agent" | "system") {
    if (!appId || handledServiceEndedRef.current) {
      return;
    }

    handledServiceEndedRef.current = true;
    auth.logout();
    navigate(`/client/${appId}/service-ended?reason=${reason}`, { replace: true });
  }

  async function syncReadState(nextMessages: ConversationMessageDto[], conversationSessionId: string) {
    const latestMessage = nextMessages[nextMessages.length - 1];
    if (!latestMessage) {
      return;
    }

    await updateConversationReadState({
      conversationSessionId,
      latestReadMessageId: latestMessage.id,
    }, true);
  }

  async function loadLatestMessages(conversationSessionId: string, options?: { scrollToBottom?: boolean }) {
    const result = await getConversationMessages(conversationSessionId, {
      direction: "backward",
      pageSize: 50,
      useCustomerAuth: true,
    });

    setMessages(result.items);
    syncSessionStateFromMessages(result.items);
    setHasOlderMessages(result.totalCount > result.items.length);

    if (options?.scrollToBottom !== false) {
      shouldScrollToBottomRef.current = true;
    }

    await syncReadState(result.items, conversationSessionId);
  }

  async function loadNewMessages(conversationSessionId: string, options?: { scrollToBottom?: boolean }) {
    const latestMessageId = latestSyncedMessageIdRef.current;
    if (!latestMessageId) {
      return;
    }

    const result = await getConversationMessages(conversationSessionId, {
      startMessageId: latestMessageId,
      direction: "forward",
      pageSize: 50,
      useCustomerAuth: true,
    });

    if (result.items.length === 0) {
      return;
    }

    setMessages((prev) => {
      const nextMessages = mergeMessages(prev, result.items);
      syncSessionStateFromMessages(nextMessages);
      return nextMessages;
    });

    if (options?.scrollToBottom !== false) {
      shouldScrollToBottomRef.current = true;
    }

    await syncReadState(result.items, conversationSessionId);
  }

  async function loadOlderMessages() {
    if (!session?.id || messages.length === 0) {
      return;
    }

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
      const result = await getConversationMessages(session.id, {
        startMessageId: oldestMessageId,
        direction: "backward",
        pageSize: 50,
        useCustomerAuth: true,
      });

      setMessages((currentMessages) => {
        const nextMessages = mergeMessages(currentMessages, result.items);
        syncSessionStateFromMessages(nextMessages);
        return nextMessages;
      });
      setHasOlderMessages(result.totalCount > result.items.length);
    } catch (error) {
      historyRestoreRef.current = null;
      setErrorMessage(resolveErrorMessage(error, "加载更多历史消息失败，请稍后重试。"));
    } finally {
      setLoadingHistory(false);
    }
  }

  async function loadConversation() {
    if (!appId) {
      setErrorMessage("缺少应用编码，无法加载客户会话。");
      setLoading(false);
      return;
    }

    setLoading(true);
    setErrorMessage(null);

    try {
      const conversation = await getCustomerConversation(appId);

      setSession(conversation);
      await loadLatestMessages(conversation.id, { scrollToBottom: true });
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "客户会话加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  async function refreshConversationSession() {
    if (!appId) {
      return;
    }

    const conversation = await getCustomerConversation(appId);
    setSession(conversation);
  }

  useEffect(() => {
    void loadConversation();
  }, [appId]);

  useEffect(() => {
    const handler = (action: string, data: unknown) => {
      if (action === "insert-content" && typeof data === "string") {
        setDraft(data);
        // 等 React 提交 state 更新后再自动提交表单
        setTimeout(() => {
          formRef.current?.requestSubmit();
        }, 0);
      }
    };
    pluginEventBus.on("insert-content", handler);
    return () => pluginEventBus.off("insert-content", handler);
  }, []);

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
    if (!session?.id || !appId || auth.status !== "authenticated") {
      return;
    }

    let disposed = false;
    const abortController = new AbortController();
    setRealtimeStatus("connecting");

    // Store connection reference for beforeunclean disconnect signal
    let currentConnection: HubConnection | null = null;

    function buildHubUrl() {
      const gatewayBaseUrl =
        (import.meta.env.VITE_GATEWAY_BASE_URL as string | undefined)?.replace(/\/$/, "") ??
        "";
      const hubPath = "/conversation-service/hubs/conversations";
      return gatewayBaseUrl ? `${gatewayBaseUrl}${hubPath}` : hubPath;
    }

    function sendDisconnectBeacon(connection: HubConnection) {
      const connectionId = connection.connectionId;
      if (!connectionId) {
        return;
      }

      const url = `${buildHubUrl()}?id=${encodeURIComponent(connectionId)}&_=${Date.now()}`;
      // keepalive: true ensures the request completes even during page unload
      fetch(url, { method: "DELETE", keepalive: true }).catch(() => {
        // Best-effort only
      });
    }

    const beforeUnloadHandler = () => {
      if (currentConnection) {
        sendDisconnectBeacon(currentConnection);
      }
    };
    window.addEventListener("beforeunload", beforeUnloadHandler);

    const connectionPromise = createCustomerConversationConnection({
      appId,
      conversationSessionId: session.id,
      signal: abortController.signal,
      onMessage: (payload) => {
        const event = parseRealtimeEvent(payload);

        if (event?.type === "human-service-requested") {
          setSession((currentSession) => {
            if (!currentSession) {
              return currentSession;
            }

            return {
              ...currentSession,
              accessState: 1,
            };
          });
        }

        if (event?.type === "human-service-claimed") {
          setSession((currentSession) => {
            if (!currentSession) {
              return currentSession;
            }

            return {
              ...currentSession,
              accessState: 2,
              agentUserId: event.agentUserId ?? currentSession.agentUserId,
              latestServiceRecordId: event.serviceRecordId ?? currentSession.latestServiceRecordId,
              status: 0,
            };
          });
        }

        if (event?.type === "service-ended") {
          setSession((currentSession) => {
            if (!currentSession) {
              return currentSession;
            }

            if (event.endType === "CustomerEnded") {
              return {
                ...currentSession,
                accessState: 0,
                agentUserId: "",
                status: 1,
              };
            }

            return {
              ...currentSession,
              accessState: 0,
              agentUserId: "",
            };
          });

          handleServiceEnded(event.endType === "CustomerEnded" ? "customer" : event.endType === "AgentEnded" ? "agent" : "system");
        }

        if (!disposed) {
          void loadNewMessages(session.id, { scrollToBottom: true });
        }
      },
      onStateChange: (state) => {
        if (disposed) {
          return;
        }

        if (state === HubConnectionState.Connected) {
          setRealtimeStatus("connected");
          if (shouldSyncLatestOnReconnectRef.current) {
            shouldSyncLatestOnReconnectRef.current = false;
            void Promise.all([
              loadNewMessages(session.id, { scrollToBottom: false }),
              refreshConversationSession(),
            ]);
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

    void connectionPromise.then((connection) => {
      currentConnection = connection;
    }).catch(() => {
      if (!disposed) {
        setRealtimeStatus("disconnected");
      }
    });

    return () => {
      disposed = true;
      window.removeEventListener("beforeunload", beforeUnloadHandler);
      abortController.abort();
      void connectionPromise.then(async (connection) => {
        if (connection.state !== HubConnectionState.Disconnected) {
          await disposeCustomerConversationConnection(connection).catch(() => undefined);
        }
      }).catch(() => {
        return;
      });
    };
  }, [appId, auth, auth.status, navigate, session?.id]);

    async function handleSend(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const messageContent = draft.trim();
    if (!messageContent || sending) {
      return;
    }

    setSending(true);
    setErrorMessage(null);
    setSuccessMessage(null);
    setDraft("");
    shouldScrollToBottomRef.current = true;

    const optimisticId = Date.now() - 0xFFFFFFFFFFFF;  // negative, newer = larger (sorts after older)
    const optimisticLocalId = Date.now().toString(36) + Math.random().toString(36).slice(2, 10);
    const customerId = auth.tokens?.customerId ?? "";
    const optimisticMessage: ClientMessage = {
      id: optimisticId,
      appId,
      conversationSessionId: session?.id ?? "",
      customerId,
      senderType: 2,
      senderId: customerId,
      messageContent: JSON.stringify({ messageType: "text", content: messageContent }),
      sentAtUtc: new Date().toISOString(),
      isRead: true,
      _sending: true,
      _localId: optimisticLocalId,
    };

    setMessages((current) => {
      const next = [...current, optimisticMessage];
      syncSessionStateFromMessages(next);
      return next;
    });

    try {
      const response = await sendCustomerMessage({ appId, messageContent }, true);
      shouldScrollToBottomRef.current = true;

      if (response.senderType === 0) {
        console.debug("[Chat] PII response", { optimisticId, optimisticLocalId, response });
        // PII rejection: remove optimistic, insert local user message + system tip
        setMessages((current) => {
          const now = Date.now();
          const userMessage: ClientMessage = {
            id: now - 0xFFFFFFFFFFFF,  // newer = larger, sorts correctly
            appId,
            conversationSessionId: session?.id ?? "",
            customerId,
            senderType: 2,
            senderId: customerId,
            messageContent: JSON.stringify({ messageType: "text", content: messageContent }),
            sentAtUtc: new Date().toISOString(),
            isRead: true,
          };
          const systemMessage: ClientMessage = {
            id: now + 1 - 0xFFFFFFFFFFFF,
            appId,
            conversationSessionId: session?.id ?? "",
            customerId,
            senderType: 0,
            senderId: "",
            messageContent: response.messageContent,
            sentAtUtc: new Date().toISOString(),
            isRead: true,
          };
          const withoutOptimistic = current.filter(msg => msg._localId !== optimisticLocalId);
          const next = mergeMessages(mergeMessages(withoutOptimistic, [userMessage]), [systemMessage]);
          console.debug("[Chat] PII setMessages", { currentLen: current.length, withoutLen: withoutOptimistic.length, nextLen: next.length, next });
          syncSessionStateFromMessages(next);
          return next;
        });
      } else {
        // Normal: remove optimistic, insert response
        setMessages((current) => {
          const withoutOptimistic = current.filter(msg => msg._localId !== optimisticLocalId);
          const next = mergeMessages(withoutOptimistic, [response]);
          console.debug("[Chat] Normal response", { optimisticLocalId, responseId: response.id, withoutLen: withoutOptimistic.length, nextLen: next.length });
          syncSessionStateFromMessages(next);
          return next;
        });
      }
    } catch (error) {
      // Mark optimistic message as failed
      setMessages((current) => {
        const next = current.map(msg =>
          msg._localId === optimisticLocalId ? { ...msg, _sendError: true, _sending: false } : msg
        );
        syncSessionStateFromMessages(next);
        return next;
      });
      setErrorMessage(resolveErrorMessage(error, "发送消息失败，请稍后重试。"));
    } finally {
      setSending(false);
    }
  }
  async function handleRequestHumanService() {
    if (!session) {
      return;
    }

    if (isHumanServiceUnavailable) {
      setErrorMessage(session.accessState === 2 ? "当前会话已有人工服务处理中，不支持重复申请。" : "当前会话已在人工服务队列中，请勿重复申请。");
      setSuccessMessage(null);
      return;
    }

    setRequestingHuman(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      await requestHumanServiceByCustomer({
        appId,
        conversationSessionId: session.id,
      }, true);
      setSession((currentSession) => {
        if (!currentSession) {
          return currentSession;
        }

        return {
          ...currentSession,
          accessState: 1,
          status: 0,
        };
      });
      setSuccessMessage("已发起人工服务请求，请等待客服接入。\n");
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "发起人工服务失败，请稍后重试。"));
    } finally {
      setRequestingHuman(false);
    }
  }

  return (
    <div className="flex h-full min-h-0 w-full min-w-0 flex-col overflow-hidden">
      <div className="flex items-center justify-between gap-3 border-b border-border-default px-4 py-2">
        <div className="flex items-center gap-3 min-w-0">
          <h1 className="text-[15px] font-semibold text-fg-default whitespace-nowrap">在线客户服务</h1>
          <span className="hidden truncate text-[13px] text-fg-muted sm:inline">
            {auth.tokens?.customerName || auth.tokens?.customerId || "客户"}
          </span>
          <StatusBadge tone={session?.accessState === 2 ? "info" : session?.accessState === 1 ? "warning" : "success"}>
            {session?.accessState === 2 ? "人工接入中" : session?.accessState === 1 ? "排队中" : "智能客服处理中"}
          </StatusBadge>
          <span className="hidden sm:inline">
            <StatusBadge tone={realtimeStatus === "connected" ? "success" : realtimeStatus === "reconnecting" ? "warning" : realtimeStatus === "connecting" ? "info" : "danger"}>
            {realtimeStatus === "connected"
              ? "已连接"
              : realtimeStatus === "reconnecting"
                ? "重连中"
                : realtimeStatus === "connecting"
                  ? "连接中"
                  : realtimeStatus === "disconnected"
                    ? "已断开"
                    : "未启动"}
          </StatusBadge>
          </span>
        </div>
        <div className="flex items-center gap-2">
          {/* 退出服务按钮暂时隐藏
          <Button onClick={() => void handleExitService()} variant="ghost">
            退出服务
          </Button>
          */}
          <span className="hidden">
            <Button disabled={requestingHuman || !session || isHumanServiceUnavailable} onClick={() => void handleRequestHumanService()} variant="secondary">
              {requestingHuman ? "提交中..." : session?.accessState === 2 ? "人工服务中" : session?.accessState === 1 ? "已申请人工" : "转人工服务"}
            </Button>
          </span>
        </div>
      </div>
      {errorMessage ? (
        <div className="mx-4 mt-3 rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      {successMessage ? (
        <div className="mx-4 mt-3 rounded-sm border border-[rgba(26,127,55,0.24)] bg-[rgba(26,127,55,0.08)] px-3 py-2 text-[12px] leading-5 text-success">
          {successMessage}
        </div>
      ) : null}
      <div className="min-h-0 flex-1 overflow-hidden px-4 py-3">
        <div className="h-full min-h-0 overflow-y-auto pr-2" ref={messageListRef}>
          <div className="flex justify-center pb-3">
            <Button disabled={loading || loadingHistory || !hasOlderMessages} onClick={() => void loadOlderMessages()} variant="ghost">
              {loadingHistory ? "加载中..." : hasOlderMessages ? "加载更早消息" : "没有更早消息了"}
            </Button>
          </div>
          <div className="space-y-3">
          {loading ? (
            <SkeletonTextBlock lines={8} />
          ) : messages.length === 0 ? (
            <div className="text-[13px] text-fg-muted">当前还没有消息，发送第一条消息开始会话。</div>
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

              const isCustomer = message.senderType === 2;
              const isSystem = message.senderType === 0;
              const clientMsg = message as ClientMessage;
              const hasSendError = clientMsg._sendError;
              const isSending = clientMsg._sending;

              return (
                <div className={`flex ${isCustomer ? "justify-end" : "justify-start"} items-start gap-1.5`} key={message.id}>
                  {hasSendError && isCustomer ? (
                    <span className="mt-2 flex h-4 w-4 shrink-0 items-center justify-center rounded-full border border-danger text-[10px] font-bold leading-none text-danger">!</span>
                  ) : isSending && isCustomer ? (
                    <svg className="mt-2 h-3.5 w-3.5 shrink-0 text-fg-muted" viewBox="0 0 16 16" fill="none">
                      <circle cx="8" cy="8" r="6" stroke="currentColor" strokeWidth="2" strokeDasharray="40 10" strokeLinecap="round">
                        <animateTransform attributeName="transform" type="rotate" from="0 8 8" to="360 8 8" dur="0.6s" repeatCount="indefinite" />
                      </circle>
                    </svg>
                  ) : null}
                  <div
                    className={`max-w-[80%] rounded-md border px-3 py-2 ${
                      isCustomer
                        ? "border-[rgba(9,105,218,0.18)] bg-[rgba(9,105,218,0.08)] text-fg-default shadow-[inset_0_1px_0_rgba(255,255,255,0.35)]"
                        : isSystem
                          ? "border-border-default bg-canvas-subtle text-fg-muted"
                          : "border-border-default bg-canvas-default text-fg-default"
                    }`}
                  >
                    <div className={`text-[11px] font-semibold ${isCustomer ? "text-[rgba(9,105,218,0.88)]" : "text-fg-muted"}`}>
                      {message.senderType === 2 ? "我" : message.senderType === 1 ? "客服" : "系统"}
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
                    <div className={`mt-2 text-[11px] ${isCustomer ? "text-[rgba(9,105,218,0.72)]" : "text-fg-muted"}`}>
                      {formatDateTime(message.sentAtUtc)}
                    </div>
                  </div>
                </div>
              );
            })
          )}
          </div>
        </div>
      </div>
      <form ref={formRef} className="px-4 py-2 sm:py-2" style={{ paddingBottom: "env(safe-area-inset-bottom, 8px)" }} onSubmit={handleSend}>
        <div className="rounded-lg border border-border-default bg-canvas-default">
          <textarea
            ref={textareaRef}
            className="block w-full resize-none border-none bg-transparent px-3 py-1.5 text-[16px] text-fg-default outline-none transition-all focus:ring-0 leading-tight sm:text-[13px]"
            maxLength={300}
            onChange={(event) => {
              setDraft(event.target.value);
              const el = textareaRef.current;
              if (el) {
                el.style.height = "auto";
                el.style.height = Math.min(el.scrollHeight, 120) + "px";
              }
            }}
            onKeyDown={(e) => {
              if (e.key === "Enter" && !e.shiftKey && !e.ctrlKey && !e.metaKey) {
                e.preventDefault();
                e.currentTarget.form?.requestSubmit();
              }
            }}
            placeholder="输入你的问题"
            value={draft}
          />
          <div className="flex items-center justify-between px-3 pb-1.5">
            <span className="text-[11px] text-fg-muted">
              {draft.length}/300
              <span className="ml-3 hidden text-fg-subtle sm:inline">Enter 发送，Ctrl+Enter 换行</span>
            </span>
            <div className="flex items-center gap-2">
              <Button className="hidden sm:inline-flex" disabled={loading} onClick={() => void loadConversation()} type="button" variant="ghost">
                刷新消息
              </Button>
              <Button className="min-w-16 touch-manipulation" disabled={sending || !draft.trim()} type="submit" variant="primary">
                {sending ? "发送中..." : <><span className="sm:hidden">发送</span><span className="hidden sm:inline">发送消息</span></>}
              </Button>
            </div>
          </div>
        </div>
      </form>
    </div>
  );
}