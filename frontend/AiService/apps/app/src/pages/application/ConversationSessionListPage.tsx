import { useEffect, useRef, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows, SkeletonDetail } from "@aiservice/ui";

import {
  getAppConversationSessions,
  getConversationMessages,
  parseConversationMessageContent,
  isConversationSystemTipMessage,
  type ConversationSessionListItemDto,
  type ConversationMessageDto,
} from "../../features/conversation/api";
import { getApplicationMembers } from "../../features/applications/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow } from "../shared/PageBlocks";

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

const STATUS_FILTERS: { label: string; value: string | undefined }[] = [
  { label: "全部", value: undefined },
  { label: "进行中", value: "Active" },
  { label: "已结束", value: "Ended" },
];

function sessionTone(status: string, accessState: string): "neutral" | "success" | "warning" | "danger" | "info" {
  if (status === "Ended") return "neutral";
  if (accessState === "Queued") return "warning";
  if (accessState === "InService") return "info";
  return "success";
}

function sessionStatusLabel(status: string, accessState: string, isCustomerOnline: boolean): string {
  if (status === "Ended") return "已结束";
  if (accessState === "InService") return "接待中";
  if (accessState === "Queued") return "排队中";
  return isCustomerOnline ? "在线" : "未接入";
}

export function ConversationSessionListPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [sessions, setSessions] = useState<ConversationSessionListItemDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [statusFilter, setStatusFilter] = useState<string | undefined>(undefined);
  const [agentMap, setAgentMap] = useState<Record<string, string>>({});
  const pageSize = 20;

  // Detail modal — messages
  const [selectedSession, setSelectedSession] = useState<ConversationSessionListItemDto | null>(null);
  const [messages, setMessages] = useState<ConversationMessageDto[]>([]);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailErrorMessage, setDetailErrorMessage] = useState<string | null>(null);
  const [loadingMore, setLoadingMore] = useState(false);
  const [hasMore, setHasMore] = useState(false);
  const messagesEndRef = useRef<HTMLDivElement>(null);

  async function loadMembers() {
    try {
      const result = await getApplicationMembers(application.id, 1, 100);
      const map: Record<string, string> = {};
      for (const m of result.items) {
        map[m.memberAccountId] = m.memberEmail || m.memberAccount;
      }
      setAgentMap(map);
    } catch {
      // 成员信息加载失败不影响列表展示
    }
  }

  useEffect(() => {
    void loadMembers();
  }, [application.id]);

  async function loadSessions(targetPage = page, filter = statusFilter) {
    setLoading(true);
    setErrorMessage(null);
    try {
      const status = filter || undefined;
      const result = await getAppConversationSessions(application.appId, status, targetPage, pageSize);
      setSessions(result.items);
      setTotalCount(result.totalCount);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载会话列表失败。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    setPage(1);
    void loadSessions(1, statusFilter);
  }, [application.appId, statusFilter]);

  function goToPage(newPage: number) {
    setPage(newPage);
    void loadSessions(newPage, statusFilter);
  }

  function handleFilterChange(filter: string | undefined) {
    setStatusFilter(filter);
    setPage(1);
  }

  async function openDetail(session: ConversationSessionListItemDto) {
    setSelectedSession(session);
    setDetailLoading(true);
    setDetailErrorMessage(null);
    setMessages([]);
    setHasMore(false);
    try {
      const result = await getConversationMessages(session.sessionId, { direction: "backward", pageSize: 20 });
      setMessages(result.items);
      setHasMore(result.items.length === 20);
    } catch (error) {
      setDetailErrorMessage(resolveErrorMessage(error, "加载对话记录失败。"));
    } finally {
      setDetailLoading(false);
    }
  }

  function closeDetail() {
    setSelectedSession(null);
    setMessages([]);
    setDetailErrorMessage(null);
    setHasMore(false);
  }

  async function loadOlderMessages() {
    if (!selectedSession || messages.length === 0) return;
    const oldestId = messages[0].id;
    setLoadingMore(true);
    setDetailErrorMessage(null);
    try {
      const result = await getConversationMessages(selectedSession.sessionId, { direction: "backward", pageSize: 20, startMessageId: oldestId });
      setMessages(prev => [...result.items, ...prev]);
      setHasMore(result.items.length === 20);
    } catch (error) {
      setDetailErrorMessage(resolveErrorMessage(error, "加载更早消息失败。"));
    } finally {
      setLoadingMore(false);
    }
  }

  const totalPages = Math.ceil(totalCount / pageSize);

  const activeFilterLabel = STATUS_FILTERS.find(f => f.value === statusFilter)?.label ?? "全部";

  return (
    <div className="space-y-4">
      <PageHeader
        title={`${application.name} · 会话列表`}
        description="查看所有会话记录，按更新时间倒序排列。"
        actions={
          <Button onClick={() => { setPage(1); void loadSessions(1, statusFilter); }} variant="secondary">
            刷新
          </Button>
        }
      />

      {/* Filter pills */}
      <div className="flex gap-1 px-4">
        {STATUS_FILTERS.map(f => (
          <button
            key={f.label}
            className={`rounded-sm px-3 py-1.5 text-[12px] font-medium transition-colors ${
              statusFilter === f.value
                ? "bg-canvas-subtle text-fg-default"
                : "text-fg-muted hover:bg-canvas-subtle hover:text-fg-default"
            }`}
            onClick={() => handleFilterChange(f.value)}
            type="button"
          >
            {f.label}
          </button>
        ))}
      </div>

      {errorMessage ? (
        <div className="mx-4 rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      {loading ? (
        <SkeletonListRows rows={5} />
      ) : sessions.length === 0 ? (
        <div className="px-4 py-6 text-[13px] text-fg-muted">
          {statusFilter ? `暂无${activeFilterLabel}的会话。` : "暂无会话。"}
        </div>
      ) : (
        <>
          {sessions.map(session => (
            <ListRow
              action={
                <Button onClick={() => void openDetail(session)} variant="ghost">
                  查看记录
                </Button>
              }
              detail={
                <span className="text-[12px] text-fg-muted">{sessionStatusLabel(session.status, session.accessState, session.isCustomerOnline)}</span>
              }
              extra={
                session.isCustomerOnline && session.status !== "Ended" ? (
                  <span className="inline-block h-2 w-2 rounded-full bg-[rgb(26,127,55)]" title="在线" />
                ) : null
              }
              key={session.sessionId}
              meta={`${session.messageCount} 条消息${session.agentUserId ? ` · 客服: ${agentMap[session.agentUserId] ?? session.agentUserId}` : ""} · ${formatDate(session.lastConversationAtUtc)}`}
              title={session.customerDescription ? `客户 ${session.customerId} · ${session.customerDescription}` : `客户 ${session.customerId}`}
              tone={sessionTone(session.status, session.accessState)}
            />
          ))}
          {totalPages > 1 ? (
            <div className="flex items-center justify-between border-t border-border-default px-4 py-3">
              <span className="text-[12px] text-fg-muted">
                第 {page} / {totalPages} 页，共 {totalCount} 条
              </span>
              <div className="flex gap-2">
                <Button disabled={page <= 1} onClick={() => goToPage(page - 1)} variant="secondary">上一页</Button>
                <Button disabled={page >= totalPages} onClick={() => goToPage(page + 1)} variant="secondary">下一页</Button>
              </div>
            </div>
          ) : null}
        </>
      )}

      {/* Messages Modal */}
      {selectedSession ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[90vh] w-full max-w-5xl overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between gap-3 border-b border-border-default px-4 py-3">
              <div>
                <h3 className="text-[16px] font-semibold text-fg-default">会话记录</h3>
                <p className="mt-1 text-[12px] text-fg-muted">
                  客户 {selectedSession.customerId}{selectedSession.agentUserId ? ` · 客服 ${agentMap[selectedSession.agentUserId] ?? selectedSession.agentUserId}` : ""} · {sessionStatusLabel(selectedSession.status, selectedSession.accessState, selectedSession.isCustomerOnline)} · 共 {selectedSession.messageCount} 条消息
                </p>
              </div>
              <Button onClick={closeDetail} variant="ghost">关闭</Button>
            </div>
            <div className="space-y-4 px-4 py-4">
              {detailErrorMessage ? (
                <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
                  {detailErrorMessage}
                </div>
              ) : null}
              <div className="max-h-[60vh] overflow-y-auto rounded-sm border border-border-default bg-canvas-subtle p-4">
                {detailLoading ? (
                  <SkeletonDetail />
                ) : messages.length === 0 ? (
                  <div className="text-[13px] text-fg-muted">暂无对话内容。</div>
                ) : (
                  <div className="space-y-3">
                    {hasMore ? (
                      <div className="flex justify-center">
                        <Button
                          disabled={loadingMore}
                          onClick={() => void loadOlderMessages()}
                          variant="ghost"
                        >
                          {loadingMore ? "加载中..." : "加载更早消息"}
                        </Button>
                      </div>
                    ) : null}
                    {messages.map((message) => {
                      const parsed = parseConversationMessageContent(message.messageContent);
                      const isSystemTip = isConversationSystemTipMessage(message);
                      const isAgent = message.senderType === 1;
                      const isCustomer = message.senderType === 2;

                      if (isSystemTip) {
                        return (
                          <div className="flex justify-center" key={message.id}>
                            <div className="max-w-[70%] rounded-full border border-border-default bg-canvas-default px-3 py-1.5 text-center text-[12px] leading-5 text-fg-muted">
                              <span>{String(parsed.content)}</span>
                              <span className="ml-2">{formatDate(message.sentAtUtc)}</span>
                            </div>
                          </div>
                        );
                      }

                      return (
                        <div className={`flex ${isAgent ? "justify-end" : "justify-start"}`} key={message.id}>
                          <div className={`max-w-[80%] rounded-md border px-3 py-2 ${
                            isAgent
                              ? "border-transparent bg-accent text-fg-onEmphasis"
                              : "border-border-default bg-canvas-default text-fg-default"
                          }`}>
                            <div className={`text-[11px] font-semibold ${isAgent ? "text-fg-onEmphasis/90" : "text-fg-muted"}`}>
                              {isAgent ? "客服" : isCustomer ? "客户" : "系统"}
                            </div>
                            <div className="mt-1 whitespace-pre-wrap text-[13px] leading-6">{String(parsed.content)}</div>
                            <div className={`mt-2 text-[11px] ${isAgent ? "text-fg-onEmphasis/80" : "text-fg-muted"}`}>
                              {formatDate(message.sentAtUtc)}
                            </div>
                          </div>
                        </div>
                      );
                    })}
                    <div ref={messagesEndRef} />
                  </div>
                )}
              </div>
              <div className="text-[12px] text-fg-muted">
                共 {messages.length} 条消息{hasMore ? "，点击「加载更早消息」查看完整记录" : ""}
              </div>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
