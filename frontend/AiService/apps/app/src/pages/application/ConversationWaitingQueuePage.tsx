import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";

import { Button, SkeletonListRows } from "@aiservice/ui";

import {
  buildConversationWorkspacePath,
  claimHumanService,
  claimNextHumanService,
  getHumanServiceQueue,
  type HumanServiceQueueEntryDto,
} from "../../features/conversation/api";
import type { ApplicationRouteContext } from "../../layouts/ApplicationLayout";
import { resolveErrorMessage } from "../../lib/error-message";
import { ListRow } from "../shared/PageBlocks";

function formatDateTime(value: string) {
  return new Date(value).toLocaleString("zh-CN", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

async function openWorkspace(applicationId: string, sessionId: string, customerId: string, appId: string) {
  const workspacePath = buildConversationWorkspacePath(applicationId, sessionId, customerId, appId);
  window.open(workspacePath, "客服工作台", "width=1200,height=800,location=no,noopener,noreferrer");
}

export function ConversationWaitingQueuePage() {
  const { application } = useOutletContext<ApplicationRouteContext>();
  const [queueEntries, setQueueEntries] = useState<HumanServiceQueueEntryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [claiming, setClaiming] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  async function loadQueue() {
    setLoading(true);
    setErrorMessage(null);

    try {
      const result = await getHumanServiceQueue(application.appId, 2);
      setQueueEntries(result.items);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "待接待客户列表加载失败，请稍后重试。"));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadQueue();
  }, [application.appId]);

  async function handleClaimNext() {
    setClaiming(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const session = await claimNextHumanService(application.appId);
      setSuccessMessage(`已认领客户 ${session.customerId}，正在打开客服工作台。`);
      await loadQueue();

      openWorkspace(application.id, session.id, session.customerId, application.appId);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "认领客户失败，请稍后重试。"));
    } finally {
      setClaiming(false);
    }
  }

  async function handleClaim(entryId: string) {
    setClaiming(true);
    setErrorMessage(null);
    setSuccessMessage(null);

    try {
      const session = await claimHumanService(entryId, application.appId);
      setSuccessMessage(`已认领客户 ${session.customerId}，正在打开客服工作台。`);
      await loadQueue();

      openWorkspace(application.id, session.id, session.customerId, application.appId);
    } catch (error) {
      setErrorMessage(resolveErrorMessage(error, "认领客户失败，请稍后重试。"));
    } finally {
      setClaiming(false);
    }
  }

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between gap-3 px-4 pt-4">
        <div className="text-[12px] leading-5 text-fg-muted">
          当前已分派给您 {queueEntries.length} 条，点击认领开始服务。
        </div>
        <div className="flex gap-2">
          <Button disabled={claiming || queueEntries.length === 0} onClick={() => void handleClaimNext()} variant="primary">
            {claiming ? "认领中..." : "认领下一个"}
          </Button>
          <Button onClick={() => void loadQueue()} variant="secondary">
            刷新列表
          </Button>
        </div>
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
      ) : queueEntries.length === 0 ? (
        <div className="px-4 py-6 text-[13px] text-fg-muted">暂无已分派的客户。</div>
      ) : (
        queueEntries.map((entry) => (
          <ListRow
            action={
              <Button disabled={claiming} onClick={() => void handleClaim(entry.id)} variant="primary">
                {claiming ? "认领中..." : "认领"}
              </Button>
            }
            detail={entry.assignedAgentUserId ? `已分派给 ${entry.assignedAgentUserId}` : "已分派"}
            key={entry.id}
            meta={`申请时间 ${formatDateTime(entry.requestedAtUtc)}`}
            title={`客户 ${entry.customerId}`}
            tone="warning"
          />
        ))
      )}
    </div>
  );
}