import { useEffect, useState } from "react";

import { Button, PageHeader, SkeletonListRows, StatusBadge } from "@aiservice/ui";

import {
  queryAuditLogs,
  type AuditLogEntryDto,
  type AuditLogQueryDto,
  AUDIT_ACTION_TYPES,
  AUDIT_SERVICES,
  formatActionTime,
  getActionTypeLabel,
} from "../../features/auditlog/api";
import { getCreatedApplications } from "../../features/applications/api";
import { useAuth } from "../../auth/AuthProvider";
import { resolveErrorMessage } from "../../lib/error-message";
import { SectionCard } from "../shared/PageBlocks";

type Props = {
  defaultAppId?: string;
};

export function AuditLogPage({ defaultAppId }: Props) {
  const auth = useAuth();
  const [items, setItems] = useState<AuditLogEntryDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [expandedId, setExpandedId] = useState<string | null>(null);
  const [ownedAppIds, setOwnedAppIds] = useState<string[]>([]);

  // Filter state
  const [filterAccountId, setFilterAccountId] = useState("");
  const [filterTargetUserId, setFilterTargetUserId] = useState("");
  const [filterActionType, setFilterActionType] = useState("");
  const [filterResult, setFilterResult] = useState("");
  const [filterServiceName, setFilterServiceName] = useState("");
  const [filterStartTime, setFilterStartTime] = useState("");
  const [filterEndTime, setFilterEndTime] = useState("");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const isUserPage = !defaultAppId;

  function buildQuery(): AuditLogQueryDto {
    const query: AuditLogQueryDto = {
      accountId: filterAccountId || null,
      targetUserId: filterTargetUserId || null,
      actionType: filterActionType || null,
      result: filterResult || null,
      serviceName: filterServiceName || null,
      appId: defaultAppId || null,
      startTime: filterStartTime ? new Date(filterStartTime).toISOString() : null,
      endTime: filterEndTime ? new Date(filterEndTime).toISOString() : null,
      page,
      pageSize,
    };

    // On user page, auto-scope to current user and their owned apps
    if (isUserPage && auth.user) {
      query.selfScope = true;
      query.accountId = auth.user.id;
      if (ownedAppIds.length > 0) {
        query.ownedAppIds = ownedAppIds;
      }
    }

    return query;
  }

  async function loadData() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await queryAuditLogs(buildQuery());
      setItems(result.items);
      setTotalCount(result.totalCount);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "审计日志查询失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page]);

  // Reload when defaultAppId changes (e.g. navigating between apps)
  useEffect(() => {
    setPage(1);
    setOwnedAppIds([]);

    if (isUserPage && auth.user) {
      // Fetch user's owned apps for self-scoped filtering
      getCreatedApplications()
        .then((apps) => {
          const ids = apps.map((a) => a.appId);
          setOwnedAppIds(ids);
        })
        .catch(() => {});
    }

    void loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [defaultAppId]);

  // Re-fetch when owned app IDs arrive on user page
  useEffect(() => {
    if (isUserPage && ownedAppIds.length > 0) {
      void loadData();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [ownedAppIds]);

  function handleSearch() {
    setPage(1);
    void loadData();
  }

  function handleReset() {
    setFilterAccountId("");
    setFilterTargetUserId("");
    setFilterActionType("");
    setFilterResult("");
    setFilterServiceName("");
    setFilterStartTime("");
    setFilterEndTime("");
    setPage(1);
    void loadData();
  }

  const totalPages = Math.ceil(totalCount / pageSize);

  function renderResultBadge(result: string) {
    if (result === "Success") {
      return <StatusBadge tone="success">成功</StatusBadge>;
    }
    return <StatusBadge tone="danger">失败</StatusBadge>;
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title={defaultAppId ? "应用审计日志" : "审计日志"}
        description={defaultAppId ? "查看当前应用的操作日志。" : "查看您自己的操作日志以及您创建的应用的操作日志。"}
        actions={
          <Button onClick={() => void loadData()} variant="secondary">
            刷新
          </Button>
        }
      />

      {errorMessage ? (
        <div className="rounded-sm border border-[rgba(207,34,46,0.24)] bg-[rgba(207,34,46,0.08)] px-3 py-2 text-[12px] leading-5 text-danger">
          {errorMessage}
        </div>
      ) : null}

      <SectionCard description="设置查询条件后点击「查询」按钮" title="查询条件">
        <div className="space-y-3 px-4 py-4">
          <div className="grid grid-cols-1 gap-3 md:grid-cols-4">
            <div>
              <label className="mb-1 inline-block text-[12px] font-semibold text-fg-default">账号 ID</label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => setFilterAccountId(e.target.value)}
                placeholder="操作者账号 ID"
                value={filterAccountId}
              />
            </div>
            <div>
              <label className="mb-1 inline-block text-[12px] font-semibold text-fg-default">用户 ID</label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => setFilterTargetUserId(e.target.value)}
                placeholder="被操作用户 ID"
                value={filterTargetUserId}
              />
            </div>
            <div>
              <label className="mb-1 inline-block text-[12px] font-semibold text-fg-default">所属服务</label>
              <select
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => setFilterServiceName(e.target.value)}
                value={filterServiceName}
              >
                <option value="">全部</option>
                {AUDIT_SERVICES.map((s) => (
                  <option key={s.value} value={s.value}>{s.label}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 inline-block text-[12px] font-semibold text-fg-default">操作类型</label>
              <select
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => setFilterActionType(e.target.value)}
                value={filterActionType}
              >
                <option value="">全部</option>
                {AUDIT_ACTION_TYPES.map((t) => (
                  <option key={t.value} value={t.value}>{t.label}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 inline-block text-[12px] font-semibold text-fg-default">操作结果</label>
              <select
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => setFilterResult(e.target.value)}
                value={filterResult}
              >
                <option value="">全部</option>
                <option value="Success">成功</option>
                <option value="Failure">失败</option>
              </select>
            </div>
            <div>
              <label className="mb-1 inline-block text-[12px] font-semibold text-fg-default">开始时间</label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => setFilterStartTime(e.target.value)}
                type="datetime-local"
                value={filterStartTime}
              />
            </div>
            <div>
              <label className="mb-1 inline-block text-[12px] font-semibold text-fg-default">结束时间</label>
              <input
                className="h-9 w-full rounded-sm border border-border-default bg-canvas-default px-3 text-[14px] text-fg-default outline-none transition focus:border-accent focus:ring-4 focus:ring-[rgba(9,105,218,0.3)]"
                onChange={(e) => setFilterEndTime(e.target.value)}
                type="datetime-local"
                value={filterEndTime}
              />
            </div>
          </div>
          <div className="flex gap-2">
            <Button onClick={handleSearch}>查询</Button>
            <Button onClick={handleReset} variant="secondary">重置</Button>
          </div>
        </div>
      </SectionCard>

      <SectionCard description={totalCount > 0 ? `共 ${totalCount} 条记录` : ""} title="查询结果">
        {loading ? (
          <SkeletonListRows rows={5} />
        ) : items.length === 0 ? (
          <div className="px-4 py-8 text-center text-[14px] text-fg-muted">暂无审计日志</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-[13px]">
              <thead>
                <tr className="border-b border-border-default bg-canvas-subtle text-left text-[12px] font-semibold text-fg-muted">
                  <th className="px-3 py-2">时间</th>
                  <th className="px-3 py-2">账号 ID</th>
                  <th className="px-3 py-2">用户 ID</th>
                  <th className="px-3 py-2">操作类型</th>
                  <th className="px-3 py-2">操作结果</th>
                  <th className="px-3 py-2">资源类型</th>
                  <th className="px-3 py-2">描述</th>
                  <th className="px-3 py-2">应用 ID</th>
                  <th className="px-3 py-2">耗时</th>
                  <th className="px-3 py-2">备注</th>
                </tr>
              </thead>
              <tbody>
                {items.map((item) => (
                  <>
                    <tr
                      key={item.id}
                      className="cursor-pointer border-b border-border-default transition hover:bg-canvas-subtle"
                      onClick={() => setExpandedId(expandedId === item.id ? null : item.id)}
                    >
                      <td className="whitespace-nowrap px-3 py-2 text-fg-default">
                        {formatActionTime(item.actionTime)}
                      </td>
                      <td className="max-w-[140px] truncate px-3 py-2 font-mono text-[12px] text-fg-muted">
                        {item.accountId ?? "-"}
                      </td>
                      <td className="max-w-[140px] truncate px-3 py-2 font-mono text-[12px] text-fg-muted">
                        {item.targetUserId ?? "-"}
                      </td>
                      <td className="whitespace-nowrap px-3 py-2 text-fg-default">
                        {getActionTypeLabel(item.actionType)}
                      </td>
                      <td className="px-3 py-2">{renderResultBadge(item.result)}</td>
                      <td className="px-3 py-2 text-fg-muted">{item.resourceType ?? "-"}</td>
                      <td className="max-w-[200px] truncate px-3 py-2 text-fg-default">
                        {item.description ?? "-"}
                      </td>
                      <td className="max-w-[140px] truncate px-3 py-2 font-mono text-[12px] text-fg-muted">
                        {item.appId ?? "-"}
                      </td>
                      <td className="whitespace-nowrap px-3 py-2 text-fg-muted">
                        {item.durationMs != null ? `${item.durationMs}ms` : "-"}
                      </td>
                      <td className="max-w-[150px] truncate px-3 py-2 text-fg-muted">
                        {item.remarks ?? "-"}
                      </td>
                    </tr>
                    {expandedId === item.id && item.detail ? (
                      <tr key={`${item.id}-detail`}>
                        <td className="border-b border-border-default bg-canvas-subtle px-4 py-3" colSpan={10}>
                          <pre className="max-h-48 overflow-auto whitespace-pre-wrap text-[12px] text-fg-muted">
                            {(() => {
                              try {
                                return JSON.stringify(JSON.parse(item.detail), null, 2);
                              } catch {
                                return item.detail;
                              }
                            })()}
                          </pre>
                        </td>
                      </tr>
                    ) : null}
                  </>
                ))}
              </tbody>
            </table>

            {totalPages > 1 ? (
              <div className="flex items-center justify-between border-t border-border-default px-4 py-3">
                <span className="text-[12px] text-fg-muted">
                  第 {page} / {totalPages} 页，共 {totalCount} 条
                </span>
                <div className="flex gap-2">
                  <Button
                    disabled={page <= 1}
                    onClick={() => setPage(page - 1)}
                    variant="secondary"
                  >
                    上一页
                  </Button>
                  <Button
                    disabled={page >= totalPages}
                    onClick={() => setPage(page + 1)}
                    variant="secondary"
                  >
                    下一页
                  </Button>
                </div>
              </div>
            ) : null}
          </div>
        )}
      </SectionCard>
    </div>
  );
}
