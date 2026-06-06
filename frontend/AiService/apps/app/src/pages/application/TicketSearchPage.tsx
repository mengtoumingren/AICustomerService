import { useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import {
  addTicketReply,
  getTicket,
  searchTickets,
  ticketStatusTone,
  TICKET_PRIORITY_LABELS,
  TICKET_STATUS_LABELS,
  type TicketDto,
} from "../../features/tickets/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow, SectionCard } from "../shared/PageBlocks";
import { MarkdownContent } from "../shared/MarkdownContent";

function formatDate(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function TicketSearchPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [ticketNumber, setTicketNumber] = useState("");
  const [searchResult, setSearchResult] = useState<TicketDto | null | undefined>(undefined);
  const [searching, setSearching] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Detail modal
  const [detailTicket, setDetailTicket] = useState<TicketDto | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  // Reply/Note modal
  const [replyTicketId, setReplyTicketId] = useState<string | null>(null);
  const [replyContent, setReplyContent] = useState("");
  const [replyNote, setReplyNote] = useState("");
  const [replySubmitting, setReplySubmitting] = useState(false);

  async function handleSearch() {
    if (!ticketNumber.trim()) return;
    setSearching(true);
    setErrorMessage(null);
    setSearchResult(undefined);
    try {
      const result = await searchTickets(application.appId, ticketNumber.trim());
      setSearchResult(result);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "查询工单失败。"));
    } finally {
      setSearching(false);
    }
  }

  async function openDetail(ticketId: string) {
    setDetailLoading(true);
    setErrorMessage(null);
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
    setDetailTicket(null);
  }

  function handleAddReply(ticketId: string) {
    setReplyTicketId(ticketId);
    setReplyContent("");
    setReplyNote("");
    setErrorMessage(null);
  }

  function cancelReply() {
    setReplyTicketId(null);
    setReplyContent("");
    setReplyNote("");
  }

  async function submitReply() {
    if (!replyTicketId) return;
    if (!replyContent.trim() && !replyNote.trim()) return;
    setReplySubmitting(true);
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await addTicketReply(
        application.appId,
        replyTicketId,
        replyContent.trim() || undefined,
        replyNote.trim() || undefined,
      );
      setSuccessMessage("备注已添加。");
      setReplyTicketId(null);
      setReplyContent("");
      setReplyNote("");
      if (detailTicket && detailTicket.id === replyTicketId) {
        void openDetail(replyTicketId);
      }
      // Re-search to refresh
      void handleSearch();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "添加备注失败。"));
    } finally {
      setReplySubmitting(false);
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={`${application.name} · 工单查询`}
        description="输入工单号查询工单，可查看详情和添加备注。"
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

      {/* Search */}
      <SectionCard description="输入工单号进行精确查询" title="工单查询">
        <div className="flex gap-2 border-b border-border-default px-4 py-3">
          <input
            className="flex-1 rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
            onKeyDown={(e) => { if (e.key === "Enter") void handleSearch(); }}
            placeholder="请输入工单号..."
            type="text"
            value={ticketNumber}
            onChange={(e) => setTicketNumber(e.target.value)}
          />
          <Button disabled={searching || !ticketNumber.trim()} onClick={() => void handleSearch()} variant="primary">
            {searching ? "查询中..." : "查询"}
          </Button>
        </div>

        {/* Search Result */}
        {searchResult === undefined ? null : searching ? (
          <SkeletonListRows rows={3} />
        ) : searchResult === null ? (
          <div className="px-4 py-6 text-[13px] text-fg-muted">未找到匹配的工单。</div>
        ) : (
          <ListRow
            action={
              <div className="flex flex-wrap gap-2">
                <Button onClick={() => void openDetail(searchResult.id)} variant="ghost">详情</Button>
                <Button onClick={() => handleAddReply(searchResult.id)} variant="secondary">添加备注</Button>
              </div>
            }
            detail={
              <span>{TICKET_STATUS_LABELS[searchResult.status] ?? searchResult.status}</span>
            }
            key={searchResult.id}
            meta={`#${searchResult.ticketNumber} · ${TICKET_PRIORITY_LABELS[searchResult.priority] ?? searchResult.priority} · ${formatDate(searchResult.createdAtUtc)}${searchResult.assignedAgentUserId ? ` · 客服: ${searchResult.assignedAgentName ?? searchResult.assignedAgentUserId}` : ""}`}
            title={searchResult.title}
            tone={ticketStatusTone(searchResult.status)}
          />
        )}
      </SectionCard>

      {/* Detail Modal */}
      {detailTicket ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[85vh] w-full max-w-2xl overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <div>
                <h2 className="text-[16px] font-semibold text-fg-default">
                  {detailLoading ? "加载中..." : detailTicket.title}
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
            ) : (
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
                          {reply.content ? (
                            <div className="mt-1 text-[13px] text-fg-default">
                              <MarkdownContent content={reply.content} />
                            </div>
                          ) : null}
                          {reply.note ? (
                            <div className="mt-1 rounded-sm border border-dashed border-border-default bg-canvas-subtle px-2 py-1 text-[12px] text-fg-muted">
                              <span className="font-semibold">备注: </span>{reply.note}
                            </div>
                          ) : null}
                        </div>
                      ))}
                    </div>
                  )}
                </div>
                <div className="flex flex-wrap gap-2 border-t border-border-default pt-4">
                  <Button onClick={() => { closeDetail(); handleAddReply(detailTicket.id); }} variant="secondary">添加备注</Button>
                </div>
              </div>
            )}
          </div>
        </div>
      ) : null}

      {/* Reply/Note Modal */}
      {replyTicketId ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="w-full max-w-lg rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <h2 className="text-[16px] font-semibold text-fg-default">添加备注</h2>
              <Button onClick={cancelReply} variant="ghost">取消</Button>
            </div>
            <div className="space-y-4 px-4 py-4">
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default">回复内容（可选，填写后会发送给客户）</label>
                <textarea
                  className="h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  onChange={(e) => setReplyContent(e.target.value)}
                  placeholder="请输入回复内容（选填，不填则不发送给客户）..."
                  value={replyContent}
                />
              </div>
              <div>
                <label className="mb-2 inline-block text-[12px] font-semibold text-fg-default">备注（仅内部可见）</label>
                <textarea
                  className="h-24 w-full rounded-sm border border-border-default bg-canvas-default px-3 py-2 text-[13px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                  onChange={(e) => setReplyNote(e.target.value)}
                  placeholder="内部备注，不会发送给客户..."
                  value={replyNote}
                />
              </div>
              <div className="flex justify-end gap-2">
                <Button onClick={cancelReply} variant="ghost">取消</Button>
                <Button
                  disabled={replySubmitting || (!replyContent.trim() && !replyNote.trim())}
                  onClick={() => void submitReply()}
                  variant="primary"
                >
                  {replySubmitting ? "提交中..." : "提交"}
                </Button>
              </div>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}
