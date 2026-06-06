import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows, StatusBadge } from "@aiservice/ui";

import {
  acceptTicket,
  closeTicket,
  getMyTickets,
  getTicket,
  processTicket,
  ticketStatusTone,
  TICKET_PRIORITY_LABELS,
  TICKET_STATUS_LABELS,
  type TicketDto,
  type TicketListItemDto,
} from "../../features/tickets/api";
import {
  getApplicationMembers,
  updateTicketServiceStatus,
  type ServiceStatus,
} from "../../features/applications/api";
import { useAuth } from "../../auth/AuthProvider";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow, SectionCard } from "../shared/PageBlocks";
import { MarkdownContent } from "../shared/MarkdownContent";

const TABS = [
  { key: "", label: "全部" },
  { key: "PendingProcess", label: "待处理" },
  { key: "Processing", label: "处理中" },
  { key: "Processed", label: "已处理" },
];

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function MyTicketsPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const auth = useAuth();
  const [tickets, setTickets] = useState<TicketListItemDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [activeTab, setActiveTab] = useState("");
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const pageSize = 20;

  // Detail modal
  const [detailTicketId, setDetailTicketId] = useState<string | null>(null);
  const [detailTicket, setDetailTicket] = useState<TicketDto | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  // Process modal
  const [processTicketId, setProcessTicketId] = useState<string | null>(null);
  const [processContent, setProcessContent] = useState("");
  const [processSubmitting, setProcessSubmitting] = useState(false);

  // Service toggle
  const [memberId, setMemberId] = useState<string | null>(null);
  const [memberTicketServiceStatus, setMemberTicketServiceStatus] = useState<ServiceStatus | null>(null);
  const [togglingService, setTogglingService] = useState(false);

  async function loadMemberStatus() {
    try {
      const result = await getApplicationMembers(application.id);
      const currentMember = result.items.find(m => m.memberAccountId === auth.user?.id);
      if (currentMember) {
        setMemberId(currentMember.id);
        setMemberTicketServiceStatus(currentMember.ticketServiceStatus);
      }
    } catch {
      // non-critical — silently ignore
    }
  }

  async function handleToggleService() {
    if (!memberId || memberTicketServiceStatus === null) return;
    setTogglingService(true);
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await updateTicketServiceStatus(application.id, memberId, memberTicketServiceStatus !== 1);
      setMemberTicketServiceStatus(memberTicketServiceStatus === 1 ? 0 : 1);
      setSuccessMessage(memberTicketServiceStatus === 1 ? "已关闭接单。" : "已开启接单。");
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "操作失败。"));
    } finally {
      setTogglingService(false);
    }
  }

  async function loadTickets(targetPage = page) {
    setLoading(true);
    setErrorMessage(null);
    try {
      const status = activeTab || undefined;
      const result = await getMyTickets(application.appId, status, targetPage, pageSize);
      setTickets(result.items ?? []);
      setTotalCount(result.totalCount ?? 0);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载工单列表失败。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    setPage(1);
    void loadTickets(1);
  }, [application.appId, activeTab]);

  useEffect(() => {
    void loadMemberStatus();
  }, [application.id]);

  function switchTab(tab: string) {
    setActiveTab(tab);
    setPage(1);
  }

  function goToPage(newPage: number) {
    setPage(newPage);
    void loadTickets(newPage);
  }

  async function openDetail(ticketId: string) {
    setDetailTicketId(ticketId);
    setDetailLoading(true);
    try {
      const result = await getTicket(application.appId, ticketId);
      setDetailTicket(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载工单详情失败。"));
    } finally {
      setDetailLoading(false);
    }
  }

  function closeDetail() {
    setDetailTicketId(null);
    setDetailTicket(null);
  }

  async function handleAccept(ticketId: string) {
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await acceptTicket(application.appId, ticketId);
      setSuccessMessage("已接受工单。");
      void loadTickets();
      if (detailTicketId === ticketId) closeDetail();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "接受工单失败。"));
    }
  }

  async function handleProcess(ticketId: string) {
    setProcessTicketId(ticketId);
    setProcessContent("");
    setErrorMessage(null);
  }

  function cancelProcess() {
    setProcessTicketId(null);
    setProcessContent("");
  }

  async function submitProcess() {
    if (!processTicketId || !processContent.trim()) return;
    setProcessSubmitting(true);
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await processTicket(application.appId, processTicketId, processContent.trim());
      setSuccessMessage("工单已处理。");
      setProcessTicketId(null);
      setProcessContent("");
      void loadTickets();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "处理工单失败。"));
    } finally {
      setProcessSubmitting(false);
    }
  }

  async function handleClose(ticketId: string) {
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await closeTicket(application.appId, ticketId);
      setSuccessMessage("工单已关闭。");
      void loadTickets();
      if (detailTicketId === ticketId) closeDetail();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "关闭工单失败。"));
    }
  }

  const totalPages = Math.ceil(totalCount / pageSize);

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 我的工单`}
        description="查看分配给您的工单，支持接受、处理和关闭。"
        actions={
          <div className="flex gap-2">
            <Button
              disabled={togglingService || memberTicketServiceStatus === null}
              onClick={() => void handleToggleService()}
              variant={memberTicketServiceStatus === 1 ? "secondary" : "primary"}
            >
              {togglingService ? "操作中..." : memberTicketServiceStatus === 1 ? "关闭接单" : "开启接单"}
            </Button>
            <Button onClick={() => { setPage(1); void loadTickets(1); }} variant="secondary">
              刷新
            </Button>
          </div>
        }
      />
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
      <SectionCard description={`当前共 ${totalCount} 条工单。`} title="我的工单">
        <div className="flex flex-wrap border-b border-border-default px-4">
          {TABS.map(tab => (
            <button
              key={tab.key}
              className={`border-b-2 px-4 py-2.5 text-[13px] font-semibold transition ${
                activeTab === tab.key
                  ? "border-accent text-accent"
                  : "border-transparent text-fg-muted hover:text-fg-default"
              }`}
              onClick={() => switchTab(tab.key)}
            >
              {tab.label}
            </button>
          ))}
        </div>
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : tickets.length === 0 ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">暂无工单。</div>
        ) : (
          <>
            {tickets.map(ticket => (
              <ListRow
                action={
                  <div className="flex flex-wrap gap-2">
                    <Button onClick={() => void openDetail(ticket.id)} variant="ghost">详情</Button>
                    {ticket.status === "PendingProcess" ? (
                      <Button onClick={() => void handleAccept(ticket.id)} variant="primary">接受</Button>
                    ) : null}
                    {ticket.status === "Processing" ? (
                      <Button onClick={() => void handleProcess(ticket.id)} variant="primary">处理</Button>
                    ) : null}
                    {ticket.status === "Processed" ? (
                      <Button onClick={() => void handleClose(ticket.id)} variant="secondary">关闭</Button>
                    ) : null}
                  </div>
                }
                detail={
                  <StatusBadge tone={ticketStatusTone(ticket.status)}>
                    {TICKET_STATUS_LABELS[ticket.status] ?? ticket.status}
                  </StatusBadge>
                }
                key={ticket.id}
                meta={`#${ticket.ticketNumber} · ${TICKET_PRIORITY_LABELS[ticket.priority] ?? ticket.priority} · ${formatDate(ticket.createdAtUtc)}`}
                title={ticket.title}
                tone={ticketStatusTone(ticket.status)}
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
      </SectionCard>

      {/* Detail Modal */}
      {detailTicketId ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[85vh] w-full max-w-2xl overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">
                  {detailLoading ? "加载中..." : detailTicket?.title ?? "工单详情"}
                </h2>
                {detailTicket ? (
                  <p className="mt-1 text-[12px] text-fg-muted">
                    #{detailTicket.ticketNumber} · {TICKET_STATUS_LABELS[detailTicket.status]}
                  </p>
                ) : null}
              </div>
              <Button onClick={closeDetail} variant="ghost">关闭</Button>
            </div>
            {detailLoading ? (
              <div className="px-4 py-6 text-[13px] text-fg-muted">加载中...</div>
            ) : detailTicket ? (
              <div className="space-y-4 overflow-auto px-4 py-4">
                <div>
                  <h3 className="mb-1 text-[12px] font-semibold text-fg-muted">工单内容</h3>
                  <div className="rounded-sm border border-border-default bg-canvas-subtle px-3 py-2 text-[13px] text-fg-default">
                    <MarkdownContent content={detailTicket.content} />
                  </div>
                </div>
                <div>
                  <h3 className="mb-1 text-[12px] font-semibold text-fg-muted">回复记录 ({detailTicket.replies?.length ?? 0})</h3>
                  {(detailTicket.replies?.length ?? 0) === 0 ? (
                    <div className="text-[13px] text-fg-muted">暂无回复。</div>
                  ) : (
                    <div className="space-y-2">
                      {detailTicket.replies.map(reply => (
                        <div key={reply.id} className="rounded-sm border border-border-default px-3 py-2">
                          <div className="flex items-center justify-between">
                            <span className="text-[11px] font-semibold text-fg-muted">
                              {reply.isFromSystem ? "系统" : reply.agentUserId}
                            </span>
                            <span className="text-[11px] text-fg-muted">{formatDate(reply.createdAtUtc)}</span>
                          </div>
                          <div className="mt-1 text-[13px] text-fg-default"><MarkdownContent content={reply.content} /></div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
                <div className="flex flex-wrap gap-2 border-t border-border-default pt-4">
                  {detailTicket.status === "PendingProcess" ? (
                    <Button onClick={() => void handleAccept(detailTicket.id)} variant="primary">接受工单</Button>
                  ) : null}
                  {detailTicket.status === "Processing" ? (
                    <Button onClick={() => { closeDetail(); void handleProcess(detailTicket.id); }} variant="primary">处理工单</Button>
                  ) : null}
                  {detailTicket.status === "Processed" ? (
                    <Button onClick={() => void handleClose(detailTicket.id)} variant="secondary">关闭工单</Button>
                  ) : null}
                </div>
              </div>
            ) : null}
          </div>
        </div>
      ) : null}

      {/* Process Modal */}
      {processTicketId ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="w-full max-w-lg rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <h2 className="text-[16px] font-semibold text-fg-default">处理工单</h2>
              <Button onClick={cancelProcess} variant="ghost">取消</Button>
            </div>
            <div className="space-y-4 px-4 py-4">
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default">回复内容</label>
                <textarea
                  className="h-32 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  onChange={(e) => setProcessContent(e.target.value)}
                  placeholder="请输入回复内容..."
                  value={processContent}
                />
              </div>
              <div className="flex justify-end gap-2">
                <Button onClick={cancelProcess} variant="ghost">取消</Button>
                <Button
                  disabled={processSubmitting || !processContent.trim()}
                  onClick={() => void submitProcess()}
                  variant="primary"
                >
                  {processSubmitting ? "提交中..." : "提交处理"}
                </Button>
              </div>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
