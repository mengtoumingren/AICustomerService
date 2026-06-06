import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows, StatusBadge } from "@aiservice/ui";

import {
  cancelTicket,
  closeTicket,
  getTicket,
  getTickets,
  manualDispatchTicket,
  setAutoDispatch,
  ticketStatusTone,
  TICKET_PRIORITY_LABELS,
  TICKET_STATUS_LABELS,
  type TicketDto,
  type TicketListItemDto,
} from "../../features/tickets/api";
import { getApplicationMembers } from "../../features/applications/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow, SectionCard } from "../shared/PageBlocks";
import { MarkdownContent } from "../shared/MarkdownContent";

const TABS = [
  { key: "", label: "全部" },
  { key: "PendingManualDispatch", label: "待分派" },
  { key: "PendingProcess", label: "待处理" },
  { key: "Processing", label: "处理中" },
  { key: "Processed", label: "已处理" },
  { key: "Closed", label: "已关闭" },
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

export function TicketListPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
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

  // Dispatch modal
  const [dispatchTicketId, setDispatchTicketId] = useState<string | null>(null);
  const [dispatchMembers, setDispatchMembers] = useState<{ id: string; account: string }[]>([]);
  const [dispatchLoading, setDispatchLoading] = useState(false);

  async function loadTickets(targetPage = page) {
    setErrorMessage(null);
    try {
      const status = activeTab || undefined;
      const result = await getTickets(application.appId, status, targetPage, pageSize);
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

  async function handleCancel(ticketId: string) {
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await cancelTicket(application.appId, ticketId);
      setSuccessMessage("工单已取消。");
      void loadTickets();
      if (detailTicketId === ticketId) closeDetail();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "取消工单失败。"));
    }
  }

  async function handleSetAutoDispatch(ticketId: string) {
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await setAutoDispatch(application.appId, ticketId);
      setSuccessMessage("已设为待自动分派。");
      void loadTickets();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "操作失败。"));
    }
  }

  async function openDispatch(ticketId: string) {
    setDispatchTicketId(ticketId);
    setDispatchLoading(true);
    setErrorMessage(null);
    try {
      const result = await getApplicationMembers(application.id);
      setDispatchMembers(
        result.items
          .filter(m => m.ticketServiceStatus === 1)
          .map(m => ({ id: m.memberAccountId, account: m.memberAccount })),
      );
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载客服列表失败。"));
    } finally {
      setDispatchLoading(false);
    }
  }

  async function handleDispatch(agentUserId: string) {
    if (!dispatchTicketId) return;
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await manualDispatchTicket(application.appId, dispatchTicketId, agentUserId);
      setSuccessMessage("工单已分派。");
      setDispatchTicketId(null);
      void loadTickets();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "分派工单失败。"));
    }
  }

  const totalPages = Math.ceil(totalCount / pageSize);

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 工单列表`}
        description="查看和管理所有工单，支持分派、处理和关闭操作。"
        actions={
          <Button onClick={() => { setPage(1); void loadTickets(1); }} variant="secondary">
            刷新
          </Button>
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
      <SectionCard description={`当前共 ${totalCount} 条工单。`} title="工单列表">
        {/* Tabs */}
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
                    <Button onClick={() => void openDetail(ticket.id)} variant="ghost">
                      详情
                    </Button>
                    {ticket.status === "PendingManualDispatch" || ticket.status === "PendingAutoDispatch" ? (
                      <Button onClick={() => void openDispatch(ticket.id)} variant="primary">
                        分派
                      </Button>
                    ) : null}
                    {ticket.status === "PendingManualDispatch" ? (
                      <Button onClick={() => void handleSetAutoDispatch(ticket.id)} variant="secondary">
                        自动分派
                      </Button>
                    ) : null}
                    {ticket.status === "Processed" ? (
                      <Button onClick={() => void handleClose(ticket.id)} variant="secondary">
                        关闭
                      </Button>
                    ) : null}
                    {ticket.status === "PendingManualDispatch" || ticket.status === "PendingAutoDispatch" || ticket.status === "PendingProcess" ? (
                      <Button onClick={() => void handleCancel(ticket.id)} variant="ghost">
                        取消
                      </Button>
                    ) : null}
                  </div>
                }
                detail={
                  <StatusBadge tone={ticketStatusTone(ticket.status)}>
                    {TICKET_STATUS_LABELS[ticket.status] ?? ticket.status}
                  </StatusBadge>
                }
                key={ticket.id}
                meta={`#${ticket.ticketNumber} · ${TICKET_PRIORITY_LABELS[ticket.priority] ?? ticket.priority}${ticket.assignedAgentUserId ? ` · 客服: ${ticket.assignedAgentName ?? ticket.assignedAgentUserId}` : ""} · ${formatDate(ticket.createdAtUtc)}`}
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
                  {detailTicket.status === "Processed" ? (
                    <Button onClick={() => void handleClose(detailTicket.id)} variant="primary">关闭工单</Button>
                  ) : null}
                  {(detailTicket.status === "PendingManualDispatch" || detailTicket.status === "PendingAutoDispatch") ? (
                    <Button onClick={() => void handleCancel(detailTicket.id)} variant="ghost">取消工单</Button>
                  ) : null}
                </div>
              </div>
            ) : null}
          </div>
        </div>
      ) : null}

      {/* Dispatch Modal */}
      {dispatchTicketId ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[85vh] w-full max-w-md overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <h2 className="text-[16px] font-semibold text-fg-default">分派工单</h2>
              <Button onClick={() => setDispatchTicketId(null)} variant="ghost">关闭</Button>
            </div>
            <div className="space-y-2 px-4 py-4">
              {dispatchLoading ? (
                <div className="text-[13px] text-fg-muted">加载客服列表...</div>
              ) : dispatchMembers.length === 0 ? (
                <div className="text-[13px] text-fg-muted">当前没有开启服务的客服可分配。</div>
              ) : (
                dispatchMembers.map(member => (
                  <div
                    key={member.id}
                    className="flex cursor-pointer items-center justify-between rounded-sm border border-border-default px-3 py-2 hover:bg-canvas-subtle"
                    onClick={() => void handleDispatch(member.id)}
                  >
                    <span className="text-[13px] font-semibold text-fg-default">{member.account}</span>
                    <Button variant="primary">分派</Button>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
