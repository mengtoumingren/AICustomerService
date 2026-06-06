import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, PageHeader, SkeletonListRows } from "@aiservice/ui";

import {
  getHumanServiceQueue,
  manualDispatch,
  type HumanServiceQueueEntryDto,
  type HumanServiceDispatchStatus,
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

function formatDispatchStatus(status: HumanServiceDispatchStatus) {
  switch (status) {
    case 0:
      return "待分派";
    case 1:
      return "待手工分派";
    case 2:
      return "已分派";
    default:
      return String(status);
  }
}

const STATUS_FILTERS: { label: string; value: HumanServiceDispatchStatus | undefined }[] = [
  { label: "全部", value: undefined },
  { label: "待分派", value: 0 },
  { label: "待手工分派", value: 1 },
  { label: "已分派", value: 2 },
];

export function ConversationPendingDispatchPage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [entries, setEntries] = useState<HumanServiceQueueEntryDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [statusFilter, setStatusFilter] = useState<HumanServiceDispatchStatus | undefined>(undefined);
  const pageSize = 20;

  // Dispatch modal
  const [dispatchModalEntryId, setDispatchModalEntryId] = useState<string | null>(null);
  const [availableAgents, setAvailableAgents] = useState<{ id: string; account: string }[]>([]);
  const [agentsLoading, setAgentsLoading] = useState(false);
  const [dispatching, setDispatching] = useState(false);

  async function loadEntries(targetPage = page, filter = statusFilter) {
    setLoading(true);
    setErrorMessage(null);
    try {
      const result = await getHumanServiceQueue(application.appId, filter, targetPage, pageSize);
      setEntries(result.items);
      setTotalCount(result.totalCount);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载客户服务队列失败。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    setPage(1);
    void loadEntries(1, statusFilter);
  }, [application.appId, statusFilter]);

  function goToPage(newPage: number) {
    setPage(newPage);
    void loadEntries(newPage, statusFilter);
  }

  function handleFilterChange(filter: HumanServiceDispatchStatus | undefined) {
    setStatusFilter(filter);
    setPage(1);
  }

  async function openDispatchModal(entryId: string) {
    setDispatchModalEntryId(entryId);
    setAgentsLoading(true);
    setErrorMessage(null);
    try {
      const result = await getApplicationMembers(application.id, 1, 100);
      setAvailableAgents(
        result.items
          .filter(m => m.customerServiceStatus === 1)
          .map(m => ({ id: m.memberAccountId, account: m.memberAccount })),
      );
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "加载客服列表失败。"));
    } finally {
      setAgentsLoading(false);
    }
  }

  async function handleDispatch(agentUserId: string) {
    if (!dispatchModalEntryId) return;
    setDispatching(true);
    setErrorMessage(null);
    setSuccessMessage(null);
    try {
      await manualDispatch({ appId: application.appId, queueEntryId: dispatchModalEntryId, agentUserId });
      setSuccessMessage("已分派。");
      setDispatchModalEntryId(null);
      void loadEntries();
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "分派失败。"));
    } finally {
      setDispatching(false);
    }
  }

  const totalPages = Math.ceil(totalCount / pageSize);

  const activeFilterLabel = STATUS_FILTERS.find(f => f.value === statusFilter)?.label ?? "全部";

  return (
    <div className="space-y-4">
      <PageHeader
        title={`${application.name} · 客户服务队列`}
        description="查看所有人工服务请求队列，支持按分派状态筛选。"
        actions={
          <Button onClick={() => { setPage(1); void loadEntries(1, statusFilter); }} variant="secondary">
            刷新
          </Button>
        }
      />

      {/* Filter tabs */}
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
      {successMessage ? (
        <div className="mx-4 rounded-sm border border-[rgba(26,127,55,0.24)] bg-[rgba(26,127,55,0.08)] px-3 py-2 text-[12px] leading-5 text-success">
          {successMessage}
        </div>
      ) : null}

      {loading ? (
        <SkeletonListRows rows={5} />
      ) : entries.length === 0 ? (
        <div className="px-4 py-6 text-[13px] text-fg-muted">
          {statusFilter ? `暂无${activeFilterLabel}状态的客户。` : "暂无客户服务队列。"}
        </div>
      ) : (
        <>
          {entries.map(entry => (
            <ListRow
              action={
                entry.dispatchStatus === 1 ? (
                  <Button onClick={() => void openDispatchModal(entry.id)} variant="primary">
                    分派
                  </Button>
                ) : entry.dispatchStatus === 2 ? (
                  <span className="text-[12px] text-fg-muted">
                    已分派给 {entry.assignedAgentUserId ?? "未知"}
                  </span>
                ) : null
              }
              detail={
                <span className="text-[12px] text-fg-muted">{formatDispatchStatus(entry.dispatchStatus)}</span>
              }
              key={entry.id}
              meta={`申请时间: ${formatDate(entry.requestedAtUtc)}`}
              title={`客户 ${entry.customerId}`}
              tone={entry.dispatchStatus === 2 ? "success" : "warning"}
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

      {/* Dispatch Modal */}
      {dispatchModalEntryId ? (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-[rgba(15,23,42,0.45)] p-4">
          <div className="max-h-[85vh] w-full max-w-md overflow-hidden rounded-sm border border-border-default bg-canvas-default shadow-xl">
            <div className="flex items-center justify-between border-b border-border-default px-4 py-3">
              <h2 className="text-[16px] font-semibold text-fg-default">分派客户</h2>
              <Button disabled={dispatching} onClick={() => setDispatchModalEntryId(null)} variant="ghost">关闭</Button>
            </div>
            <div className="space-y-2 px-4 py-4">
              {agentsLoading ? (
                <div className="text-[13px] text-fg-muted">加载客服列表...</div>
              ) : availableAgents.length === 0 ? (
                <div className="text-[13px] text-fg-muted">当前没有开启客服服务的客服可分配。</div>
              ) : (
                availableAgents.map(agent => (
                  <div
                    key={agent.id}
                    className="flex cursor-pointer items-center justify-between rounded-sm border border-border-default px-3 py-2 hover:bg-canvas-subtle"
                    onClick={() => void handleDispatch(agent.id)}
                  >
                    <span className="text-[13px] font-semibold text-fg-default">{agent.account}</span>
                    <Button disabled={dispatching} variant="primary">
                      {dispatching ? "分派中..." : "分派"}
                    </Button>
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
