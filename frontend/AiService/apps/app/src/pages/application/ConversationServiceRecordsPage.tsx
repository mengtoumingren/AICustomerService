import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, SkeletonListRows, SkeletonDetail } from "@aiservice/ui";

import {
  formatServiceEndType,
  getAppConversationServiceRecordsPaged,
  getServiceRecordMessages,
  parseConversationMessageContent,
  isConversationSystemTipMessage,
  type ConversationMessageDto,
  type ConversationServiceRecordDto,
} from "../../features/conversation/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow } from "../shared/PageBlocks";
import { getApplicationMembers } from "../../features/applications/api";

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

export function ConversationServiceRecordsPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [records, setRecords] = useState<ConversationServiceRecordDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [selectedRecord, setSelectedRecord] = useState<ConversationServiceRecordDto | null>(null);
  const [detailMessages, setDetailMessages] = useState<ConversationMessageDto[]>([]);
  const [detailTotalCount, setDetailTotalCount] = useState(0);
  const [detailPage, setDetailPage] = useState(1);
  const detailPageSize = 20;
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailErrorMessage, setDetailErrorMessage] = useState<string | null>(null);
  const [agentMap, setAgentMap] = useState<Record<string, string>>({});

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  const detailTotalPages = Math.max(1, Math.ceil(detailTotalCount / detailPageSize));

  async function loadRecords() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getAppConversationServiceRecordsPaged(application.appId, page, pageSize);
      setRecords(result.items);
      setTotalCount(result.totalCount);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "服务记录加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  async function loadDetailMessages(record: ConversationServiceRecordDto, nextPage = 1) {
    setDetailLoading(true);
    setDetailErrorMessage(null);

    try {
      const result = await getServiceRecordMessages(record.id, nextPage, detailPageSize);
      setSelectedRecord(record);
      setDetailMessages(result.items);
      setDetailTotalCount(result.totalCount);
      setDetailPage(nextPage);
    } catch (error) {
      setDetailErrorMessage(resolveErrorMessage(error, "服务期对话加载失败，请稍后重试。"));
    } finally {
      setDetailLoading(false);
    }
  }

  useEffect(() => {
    void loadRecords();
  }, [application.appId, page]);

  useEffect(() => {
    async function load() {
      try {
        const result = await getApplicationMembers(application.id, 1, 100);
        const map: Record<string, string> = {};
        for (const m of result.items) {
          map[m.memberAccountId] = m.memberEmail || m.memberAccount;
        }
        setAgentMap(map);
      } catch { /* ignore */ }
    }
    void load();
  }, [application.id]);

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between gap-3 px-4 pt-4">
        <div className="text-[12px] leading-5 text-fg-muted">
          当前按应用维度展示服务记录，包含已结束和进行中的人工接待记录。
        </div>
        <Button onClick={() => void loadRecords()} variant="secondary">
          刷新记录
        </Button>
      </div>
      {errorMessage ? (
        <div className="mx-4 rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}
      {loading ? (
        <SkeletonListRows rows={5} />
      ) : records.length === 0 ? (
        <div className="px-4 py-6 text-[13px] text-fg-muted">当前暂无可展示的服务记录。</div>
      ) : (
        <>
          {records.map((record) => (
            <ListRow
              action={
                <Button onClick={() => void loadDetailMessages(record, 1)} variant="ghost">
                  查看对话
                </Button>
              }
              detail={formatServiceEndType(record.endType)}
              key={record.id}
              meta={`客服 ${agentMap[record.agentUserId] ?? record.agentUserId} · 开始 ${formatDateTime(record.startedAtUtc)} · 结束 ${formatDateTime(record.endedAtUtc)}`}
              title={`客户 ${record.customerId}`}
              tone={record.endedAtUtc ? "success" : "info"}
            />
          ))}
          <div className="flex items-center justify-between px-4 pb-4 pt-2 text-[12px] text-fg-muted">
            <div>共 {totalCount} 条记录，第 {page} / {totalPages} 页</div>
            <div className="flex gap-2">
              <Button disabled={page <= 1} onClick={() => setPage((current) => Math.max(1, current - 1))} variant="ghost">
                上一页
              </Button>
              <Button disabled={page >= totalPages} onClick={() => setPage((current) => Math.min(totalPages, current + 1))} variant="ghost">
                下一页
              </Button>
            </div>
          </div>
        </>
      )}
      {selectedRecord ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[90vh] w-full max-w-5xl overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between gap-3 border-b border-border-default px-4 py-3">
              <div>
                <h3 className="text-[16px] font-semibold text-fg-default">服务期对话</h3>
                <p className="mt-1 text-[12px] text-fg-muted">
                  客户 {selectedRecord.customerId} · 客服 {agentMap[selectedRecord.agentUserId] ?? selectedRecord.agentUserId} · 开始 {formatDateTime(selectedRecord.startedAtUtc)}
                </p>
              </div>
              <Button onClick={() => setSelectedRecord(null)} variant="ghost">
                关闭
              </Button>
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
                ) : detailMessages.length === 0 ? (
                  <div className="text-[13px] text-fg-muted">当前服务期暂无对话内容。</div>
                ) : (
                  <div className="space-y-3">
                    {detailMessages.map((message) => {
                      const parsedMessageContent = parseConversationMessageContent(message.messageContent);
                      const isSystemTip = isConversationSystemTipMessage(message);
                      const isAgent = message.senderType === 1;

                      if (isSystemTip) {
                        return (
                          <div className="flex justify-center" key={message.id}>
                            <div className="max-w-[70%] rounded-full border border-border-default bg-canvas-default px-3 py-1.5 text-center text-[12px] leading-5 text-fg-muted">
                              <span>{String(parsedMessageContent.content)}</span>
                              <span className="ml-2">{formatDateTime(message.sentAtUtc)}</span>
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
                              {isAgent ? "客服" : message.senderType === 2 ? "客户" : "系统"} · {message.senderId}
                            </div>
                            <div className="mt-1 whitespace-pre-wrap text-[13px] leading-6">{String(parsedMessageContent.content)}</div>
                            <div className={`mt-2 text-[11px] ${isAgent ? "text-fg-onEmphasis/80" : "text-fg-muted"}`}>
                              {formatDateTime(message.sentAtUtc)}
                            </div>
                          </div>
                        </div>
                      );
                    })}
                  </div>
                )}
              </div>
              <div className="flex items-center justify-between text-[12px] text-fg-muted">
                <div>共 {detailTotalCount} 条消息，第 {detailPage} / {detailTotalPages} 页</div>
                <div className="flex gap-2">
                  <Button disabled={detailLoading || detailPage <= 1} onClick={() => selectedRecord ? void loadDetailMessages(selectedRecord, detailPage - 1) : undefined} variant="ghost">
                    上一页
                  </Button>
                  <Button disabled={detailLoading || detailPage >= detailTotalPages} onClick={() => selectedRecord ? void loadDetailMessages(selectedRecord, detailPage + 1) : undefined} variant="ghost">
                    下一页
                  </Button>
                </div>
              </div>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}